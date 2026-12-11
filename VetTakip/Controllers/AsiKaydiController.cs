using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetTakip.Data;
using VetTakip.Models;

namespace VetTakip.Controllers
{
    // Aşı kaydı ekleme, düzenleme ve silme. Kayıtlar hayvanın Detay sayfasında listelenir.
    // Sahip yalnız kendi hayvanının aşılarına dokunabilir; Admin hepsine.
    [Authorize(Roles = Roller.Sahip + "," + Roller.Admin)]
    public class AsiKaydiController : Controller
    {
        private readonly VetTakipDbContext _context;
        private readonly UserManager<Kullanici> _userManager;

        public AsiKaydiController(VetTakipDbContext context, UserManager<Kullanici> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Ekle(int hayvanId)
        {
            var hayvan = await HayvaniGetir(hayvanId);
            if (hayvan == null)
            {
                return NotFound();
            }

            var kayit = new AsiKaydi
            {
                EvcilHayvanId = hayvan.Id,
                EvcilHayvan = hayvan,
                UygulamaTarihi = DateOnly.FromDateTime(DateTime.Today)
            };
            return View(kayit);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle([Bind("EvcilHayvanId,AsiAdi,UygulamaTarihi,SonrakiTarih,Aciklama")] AsiKaydi kayit)
        {
            // Formdaki gizli hayvan id'si değiştirilmiş olabilir; sahiplik yeniden denetlenir.
            var hayvan = await HayvaniGetir(kayit.EvcilHayvanId);
            if (hayvan == null)
            {
                return NotFound();
            }

            TarihleriDenetle(kayit);

            if (ModelState.IsValid)
            {
                _context.AsiKayitlari.Add(kayit);
                await _context.SaveChangesAsync();
                TempData["msj"] = kayit.AsiAdi + " aşısı eklendi.";
                return RedirectToAction("Detay", "EvcilHayvan", new { id = hayvan.Id });
            }

            kayit.EvcilHayvan = hayvan;
            return View(kayit);
        }

        public async Task<IActionResult> Duzenle(int id)
        {
            var kayit = await KaydiGetir(id);
            if (kayit == null)
            {
                return NotFound();
            }
            return View(kayit);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, [Bind("Id,AsiAdi,UygulamaTarihi,SonrakiTarih,Aciklama")] AsiKaydi kayit)
        {
            var mevcut = await KaydiGetir(id);
            if (id != kayit.Id || mevcut == null)
            {
                return NotFound();
            }

            TarihleriDenetle(kayit);

            if (ModelState.IsValid)
            {
                // Kaydın hangi hayvana ait olduğu değiştirilemez; yalnız aşı bilgileri güncellenir.
                mevcut.AsiAdi = kayit.AsiAdi;
                mevcut.UygulamaTarihi = kayit.UygulamaTarihi;
                mevcut.SonrakiTarih = kayit.SonrakiTarih;
                mevcut.Aciklama = kayit.Aciklama;

                await _context.SaveChangesAsync();
                TempData["msj"] = mevcut.AsiAdi + " aşısı güncellendi.";
                return RedirectToAction("Detay", "EvcilHayvan", new { id = mevcut.EvcilHayvanId });
            }

            kayit.EvcilHayvanId = mevcut.EvcilHayvanId;
            kayit.EvcilHayvan = mevcut.EvcilHayvan;
            return View(kayit);
        }

        // Silmeden önce onay sayfası
        public async Task<IActionResult> Sil(int id)
        {
            var kayit = await KaydiGetir(id);
            if (kayit == null)
            {
                return NotFound();
            }
            return View(kayit);
        }

        [HttpPost, ActionName("Sil")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SilOnay(int id)
        {
            var kayit = await KaydiGetir(id);
            if (kayit == null)
            {
                return NotFound();
            }

            _context.AsiKayitlari.Remove(kayit);
            await _context.SaveChangesAsync();
            TempData["msj"] = kayit.AsiAdi + " aşı kaydı silindi.";
            return RedirectToAction("Detay", "EvcilHayvan", new { id = kayit.EvcilHayvanId });
        }

        // Hayvan, giriş yapan kullanıcının değilse (Admin hariç) null döner.
        private async Task<EvcilHayvan?> HayvaniGetir(int hayvanId)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(hayvanId);
            if (hayvan == null)
            {
                return null;
            }
            if (!User.IsInRole(Roller.Admin) && hayvan.SahipId != _userManager.GetUserId(User))
            {
                return null;
            }
            return hayvan;
        }

        // Aşı kaydını, hayvanının sahibi giriş yapan kullanıcıysa getirir.
        private async Task<AsiKaydi?> KaydiGetir(int id)
        {
            var kayit = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id);
            if (kayit == null || kayit.EvcilHayvan == null)
            {
                return null;
            }
            if (!User.IsInRole(Roller.Admin) && kayit.EvcilHayvan.SahipId != _userManager.GetUserId(User))
            {
                return null;
            }
            return kayit;
        }

        // Sunucu tarafı ek kontroller
        private void TarihleriDenetle(AsiKaydi kayit)
        {
            if (kayit.UygulamaTarihi > DateOnly.FromDateTime(DateTime.Today))
            {
                ModelState.AddModelError("UygulamaTarihi", "Uygulama tarihi bugünden sonra olamaz.");
            }
            if (kayit.SonrakiTarih != null && kayit.SonrakiTarih <= kayit.UygulamaTarihi)
            {
                ModelState.AddModelError("SonrakiTarih", "Sonraki aşı tarihi uygulama tarihinden sonra olmalıdır.");
            }
        }
    }
}
