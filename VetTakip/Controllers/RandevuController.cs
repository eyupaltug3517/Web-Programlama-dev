using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetTakip.Data;
using VetTakip.Models;
using VetTakip.Servisler;

namespace VetTakip.Controllers
{
    // Randevu alma, düzenleme, iptal, onay/red ve muayene notu.
    // Sahip kendi hayvanlarının, veteriner kendisine alınan randevuları görür; Admin hepsini görür.
    [Authorize(Roles = Roller.Sahip + "," + Roller.Veteriner + "," + Roller.Admin)]
    public class RandevuController : Controller
    {
        private readonly VetTakipDbContext _context;
        private readonly UserManager<Kullanici> _userManager;
        private readonly RandevuServisi _randevuServisi;

        public RandevuController(VetTakipDbContext context, UserManager<Kullanici> userManager, RandevuServisi randevuServisi)
        {
            _context = context;
            _userManager = userManager;
            _randevuServisi = randevuServisi;
        }

        public async Task<IActionResult> Index()
        {
            var randevular = await ErisilebilirRandevular()
                .OrderByDescending(r => r.BaslangicZamani)
                .ToListAsync();
            return View(randevular);
        }

        // Randevu bilgileri ve duruma göre yapılabilecek işlemler
        public async Task<IActionResult> Detay(int id)
        {
            var randevu = await RandevuyuGetir(id);
            if (randevu == null)
            {
                return NotFound();
            }

            // Veteriner, hayvanın aşılarını da görebilsin
            await _context.AsiKayitlari.Where(a => a.EvcilHayvanId == randevu.EvcilHayvanId).LoadAsync();

            ViewBag.SahipIslemi = SahipIslemiYapabilir(randevu);
            ViewBag.VeterinerIslemi = VeterinerIslemiYapabilir(randevu);
            return View(randevu);
        }

        // Hizmet, veteriner ve tarih seçilince sayfa bu değerlerle (GET) yeniden açılır
        // ve uygun saatler listelenir.
        [Authorize(Roles = Roller.Sahip + "," + Roller.Admin)]
        public async Task<IActionResult> Ekle(int hizmetId, int veterinerId, DateOnly? tarih)
        {
            var model = new RandevuViewModel
            {
                HizmetId = hizmetId,
                VeterinerId = veterinerId,
                Tarih = tarih
            };
            await FormuHazirla(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roller.Sahip + "," + Roller.Admin)]
        public async Task<IActionResult> Ekle(RandevuViewModel model)
        {
            model.Id = 0; // yeni kayıt: Id'yi veritabanı verir
            await HayvaniDenetle(model);

            if (ModelState.IsValid)
            {
                var randevu = new Randevu();
                BilgileriAktar(model, randevu);

                var hata = await _randevuServisi.Kaydet(randevu);
                if (hata == null)
                {
                    TempData["msj"] = "Randevu alındı. Veterinerin onayı bekleniyor.";
                    return RedirectToAction("Detay", new { id = randevu.Id });
                }
                ModelState.AddModelError("", hata);
            }

            await FormuHazirla(model);
            return View(model);
        }

        public async Task<IActionResult> Duzenle(int id, int? hizmetId, int? veterinerId, DateOnly? tarih)
        {
            var randevu = await RandevuyuGetir(id);
            if (randevu == null)
            {
                return NotFound();
            }
            if (!SahipIslemiYapabilir(randevu))
            {
                return Forbid();
            }
            if (randevu.Durum != RandevuDurumu.Bekliyor)
            {
                TempData["msj"] = "Yalnız onay bekleyen randevu düzenlenebilir.";
                return RedirectToAction("Detay", new { id });
            }

            // Formda yeni seçim yapıldıysa o, yapılmadıysa randevunun kendi değeri gelir
            var model = new RandevuViewModel
            {
                Id = randevu.Id,
                EvcilHayvanId = randevu.EvcilHayvanId,
                HizmetId = hizmetId ?? randevu.HizmetId,
                VeterinerId = veterinerId ?? randevu.VeterinerId,
                Tarih = tarih ?? DateOnly.FromDateTime(randevu.BaslangicZamani),
                Saat = TimeOnly.FromDateTime(randevu.BaslangicZamani),
                Aciklama = randevu.Aciklama
            };
            await FormuHazirla(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, RandevuViewModel model)
        {
            var randevu = await RandevuyuGetir(id);
            if (id != model.Id || randevu == null)
            {
                return NotFound();
            }
            if (!SahipIslemiYapabilir(randevu))
            {
                return Forbid();
            }
            if (randevu.Durum != RandevuDurumu.Bekliyor)
            {
                TempData["msj"] = "Yalnız onay bekleyen randevu düzenlenebilir.";
                return RedirectToAction("Detay", new { id });
            }

            await HayvaniDenetle(model);

            if (ModelState.IsValid)
            {
                BilgileriAktar(model, randevu);

                var hata = await _randevuServisi.Kaydet(randevu);
                if (hata == null)
                {
                    TempData["msj"] = "Randevu güncellendi.";
                    return RedirectToAction("Detay", new { id });
                }
                ModelState.AddModelError("", hata);
            }

            await FormuHazirla(model);
            return View(model);
        }

        // Sahip randevuyu silmez, iptal eder; kayıt geçmişte kalır.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IptalEt(int id)
        {
            var randevu = await RandevuyuGetir(id);
            if (randevu == null)
            {
                return NotFound();
            }
            if (!SahipIslemiYapabilir(randevu))
            {
                return Forbid();
            }

            bool aktif = randevu.Durum == RandevuDurumu.Bekliyor || randevu.Durum == RandevuDurumu.Onaylandi;
            if (!aktif || randevu.BaslangicZamani <= DateTime.Now)
            {
                TempData["msj"] = "Bu randevu artık iptal edilemez.";
            }
            else
            {
                randevu.Durum = RandevuDurumu.IptalEdildi;
                await _context.SaveChangesAsync();
                TempData["msj"] = "Randevu iptal edildi.";
            }
            return RedirectToAction("Detay", new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Onayla(int id)
        {
            var randevu = await RandevuyuGetir(id);
            if (randevu == null)
            {
                return NotFound();
            }
            if (!VeterinerIslemiYapabilir(randevu))
            {
                return Forbid();
            }

            if (randevu.Durum != RandevuDurumu.Bekliyor || randevu.BaslangicZamani <= DateTime.Now)
            {
                TempData["msj"] = "Yalnız onay bekleyen ve saati geçmemiş randevu onaylanabilir.";
            }
            else
            {
                randevu.Durum = RandevuDurumu.Onaylandi;
                await _context.SaveChangesAsync();
                TempData["msj"] = "Randevu onaylandı.";
            }
            return RedirectToAction("Detay", new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reddet(int id)
        {
            var randevu = await RandevuyuGetir(id);
            if (randevu == null)
            {
                return NotFound();
            }
            if (!VeterinerIslemiYapabilir(randevu))
            {
                return Forbid();
            }

            if (randevu.Durum != RandevuDurumu.Bekliyor)
            {
                TempData["msj"] = "Yalnız onay bekleyen randevu reddedilebilir.";
            }
            else
            {
                randevu.Durum = RandevuDurumu.Reddedildi;
                await _context.SaveChangesAsync();
                TempData["msj"] = "Randevu reddedildi.";
            }
            return RedirectToAction("Detay", new { id });
        }

        public async Task<IActionResult> MuayeneNotu(int id)
        {
            var randevu = await RandevuyuGetir(id);
            if (randevu == null)
            {
                return NotFound();
            }
            if (!VeterinerIslemiYapabilir(randevu))
            {
                return Forbid();
            }
            if (!NotYazilabilir(randevu))
            {
                TempData["msj"] = "Muayene notu, onaylanmış randevuya randevu gününden itibaren yazılabilir.";
                return RedirectToAction("Detay", new { id });
            }

            ViewBag.Randevu = randevu;
            return View(new MuayeneNotuViewModel { Id = id, MuayeneNotu = randevu.MuayeneNotu ?? "" });
        }

        // Not kaydedilince randevu tamamlanmış olur
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MuayeneNotu(int id, MuayeneNotuViewModel model)
        {
            var randevu = await RandevuyuGetir(id);
            if (id != model.Id || randevu == null)
            {
                return NotFound();
            }
            if (!VeterinerIslemiYapabilir(randevu))
            {
                return Forbid();
            }
            if (!NotYazilabilir(randevu))
            {
                TempData["msj"] = "Muayene notu, onaylanmış randevuya randevu gününden itibaren yazılabilir.";
                return RedirectToAction("Detay", new { id });
            }

            if (ModelState.IsValid)
            {
                randevu.MuayeneNotu = model.MuayeneNotu;
                randevu.Durum = RandevuDurumu.Tamamlandi;
                await _context.SaveChangesAsync();
                TempData["msj"] = "Muayene notu kaydedildi.";
                return RedirectToAction("Detay", new { id });
            }

            ViewBag.Randevu = randevu;
            return View(model);
        }

        // Kaydı tamamen silmek yalnız Admin'in işidir
        [Authorize(Roles = Roller.Admin)]
        public async Task<IActionResult> Sil(int id)
        {
            var randevu = await RandevuyuGetir(id);
            if (randevu == null)
            {
                return NotFound();
            }
            return View(randevu);
        }

        [HttpPost, ActionName("Sil")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roller.Admin)]
        public async Task<IActionResult> SilOnay(int id)
        {
            var randevu = await _context.Randevular.FindAsync(id);
            if (randevu == null)
            {
                return NotFound();
            }

            _context.Randevular.Remove(randevu);
            await _context.SaveChangesAsync();
            TempData["msj"] = "Randevu silindi.";
            return RedirectToAction("Index");
        }

        // Erişim denetimi: bütün action'lar randevuyu bu sorgu üzerinden arar,
        // bu yüzden ilgisiz birinin randevusu açılmaz.
        private IQueryable<Randevu> ErisilebilirRandevular()
        {
            var randevular = _context.Randevular
                .Include(r => r.EvcilHayvan).ThenInclude(e => e!.Sahip)
                .Include(r => r.Veteriner).ThenInclude(v => v!.Klinik)
                .Include(r => r.Hizmet);

            if (User.IsInRole(Roller.Admin))
            {
                return randevular;
            }
            var kullaniciId = _userManager.GetUserId(User);
            return randevular.Where(r =>
                r.EvcilHayvan!.SahipId == kullaniciId || r.Veteriner!.KullaniciId == kullaniciId);
        }

        private async Task<Randevu?> RandevuyuGetir(int id)
        {
            return await ErisilebilirRandevular().FirstOrDefaultAsync(r => r.Id == id);
        }

        // Düzenleme ve iptal: hayvanın sahibi ya da Admin
        private bool SahipIslemiYapabilir(Randevu randevu)
        {
            return User.IsInRole(Roller.Admin) || randevu.EvcilHayvan!.SahipId == _userManager.GetUserId(User);
        }

        // Onay, red ve muayene notu: randevunun veterineri ya da Admin
        private bool VeterinerIslemiYapabilir(Randevu randevu)
        {
            return User.IsInRole(Roller.Admin) || randevu.Veteriner!.KullaniciId == _userManager.GetUserId(User);
        }

        // Onaylı randevuya o gün not yazılır; yazılmış not sonradan düzeltilebilir
        private bool NotYazilabilir(Randevu randevu)
        {
            bool durumUygun = randevu.Durum == RandevuDurumu.Onaylandi || randevu.Durum == RandevuDurumu.Tamamlandi;
            return durumUygun && randevu.BaslangicZamani.Date <= DateTime.Today;
        }

        // Sahip yalnız kendi hayvanını seçebilir; Admin hepsini
        private IQueryable<EvcilHayvan> SecilebilirHayvanlar()
        {
            if (User.IsInRole(Roller.Admin))
            {
                return _context.EvcilHayvanlar;
            }
            var kullaniciId = _userManager.GetUserId(User);
            return _context.EvcilHayvanlar.Where(e => e.SahipId == kullaniciId);
        }

        private async Task HayvaniDenetle(RandevuViewModel model)
        {
            if (!await SecilebilirHayvanlar().AnyAsync(e => e.Id == model.EvcilHayvanId))
            {
                ModelState.AddModelError("EvcilHayvanId", "Geçerli bir evcil hayvan seçiniz.");
            }
        }

        private void BilgileriAktar(RandevuViewModel model, Randevu randevu)
        {
            randevu.EvcilHayvanId = model.EvcilHayvanId;
            randevu.HizmetId = model.HizmetId;
            randevu.VeterinerId = model.VeterinerId;
            randevu.BaslangicZamani = model.Tarih!.Value.ToDateTime(model.Saat!.Value);
            randevu.Aciklama = model.Aciklama;
        }

        // Formdaki açılır listeler ve (seçimler yapıldıysa) uygun saatler
        private async Task FormuHazirla(RandevuViewModel model)
        {
            ViewBag.Hayvanlar = await SecilebilirHayvanlar()
                .Include(e => e.Sahip)
                .OrderBy(e => e.Ad)
                .ToListAsync();
            ViewBag.Hizmetler = await _context.Hizmetler
                .Include(h => h.Klinik)
                .Where(h => h.Veterinerler.Any()) // en az bir veterinerin verdiği hizmetler
                .OrderBy(h => h.Klinik!.Ad).ThenBy(h => h.Ad)
                .ToListAsync();
            ViewBag.Veterinerler = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .OrderBy(v => v.Ad).ThenBy(v => v.Soyad)
                .ToListAsync();

            if (model.HizmetId > 0 && model.VeterinerId > 0 && model.Tarih != null)
            {
                ViewBag.Saatler = await _randevuServisi.UygunSaatler(
                    model.VeterinerId, model.HizmetId, model.Tarih.Value, model.Id);
            }
        }
    }
}
