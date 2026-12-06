using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetTakip.Data;
using VetTakip.Models;

namespace VetTakip.Controllers
{
    // Klinik ekleme, listeleme, düzenleme ve silme. Yalnız Admin girebilir.
    [Authorize(Roles = Roller.Admin)]
    public class KlinikController : Controller
    {
        private readonly VetTakipDbContext _context;

        public KlinikController(VetTakipDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var klinikler = await _context.Klinikler.OrderBy(k => k.Ad).ToListAsync();
            return View(klinikler);
        }

        public IActionResult Ekle()
        {
            // Formda varsayılan çalışma saatleri dolu gelsin
            var klinik = new Klinik
            {
                AcilisSaati = new TimeOnly(9, 0),
                KapanisSaati = new TimeOnly(18, 0)
            };
            return View(klinik);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle([Bind("Ad,Adres,Telefon,AcilisSaati,KapanisSaati")] Klinik klinik)
        {
            SaatleriDenetle(klinik);

            if (ModelState.IsValid)
            {
                _context.Klinikler.Add(klinik);
                await _context.SaveChangesAsync();
                TempData["msj"] = klinik.Ad + " eklendi.";
                return RedirectToAction("Index");
            }
            return View(klinik);
        }

        public async Task<IActionResult> Duzenle(int id)
        {
            var klinik = await _context.Klinikler.FindAsync(id);
            if (klinik == null)
            {
                return NotFound();
            }
            return View(klinik);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, [Bind("Id,Ad,Adres,Telefon,AcilisSaati,KapanisSaati")] Klinik klinik)
        {
            if (id != klinik.Id || !await _context.Klinikler.AnyAsync(k => k.Id == id))
            {
                return NotFound();
            }

            SaatleriDenetle(klinik);

            if (ModelState.IsValid)
            {
                _context.Klinikler.Update(klinik);
                await _context.SaveChangesAsync();
                TempData["msj"] = klinik.Ad + " güncellendi.";
                return RedirectToAction("Index");
            }
            return View(klinik);
        }

        // Silmeden önce onay sayfası
        public async Task<IActionResult> Sil(int id)
        {
            var klinik = await _context.Klinikler.FindAsync(id);
            if (klinik == null)
            {
                return NotFound();
            }
            return View(klinik);
        }

        [HttpPost, ActionName("Sil")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SilOnay(int id)
        {
            var klinik = await _context.Klinikler.FindAsync(id);
            if (klinik == null)
            {
                return NotFound();
            }

            // İlişkiler Restrict olduğu için bağlı kayıt varken silinemez.
            bool bagliKayitVar = await _context.Hizmetler.AnyAsync(h => h.KlinikId == id)
                              || await _context.Veterinerler.AnyAsync(v => v.KlinikId == id);
            if (bagliKayitVar)
            {
                TempData["msj"] = klinik.Ad + " silinemedi: önce bu kliniğe bağlı hizmet ve veterinerleri silin.";
                return RedirectToAction("Index");
            }

            _context.Klinikler.Remove(klinik);
            await _context.SaveChangesAsync();
            TempData["msj"] = klinik.Ad + " silindi.";
            return RedirectToAction("Index");
        }

        // Sunucu tarafı ek kontrol: kapanış saati açılıştan sonra olmalı
        private void SaatleriDenetle(Klinik klinik)
        {
            if (klinik.KapanisSaati <= klinik.AcilisSaati)
            {
                ModelState.AddModelError("KapanisSaati", "Kapanış saati açılış saatinden sonra olmalıdır.");
            }
        }
    }
}
