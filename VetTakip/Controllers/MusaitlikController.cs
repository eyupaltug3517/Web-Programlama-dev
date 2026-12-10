using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetTakip.Data;
using VetTakip.Models;

namespace VetTakip.Controllers
{
    // Veterinerin haftalık çalışma saatleri. Liste Veteriner/Detay sayfasındadır.
    [Authorize(Roles = Roller.Admin)]
    public class MusaitlikController : Controller
    {
        private readonly VetTakipDbContext _context;

        public MusaitlikController(VetTakipDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Ekle(int veterinerId)
        {
            var veteriner = await VeterineriGetir(veterinerId);
            if (veteriner == null)
            {
                return NotFound();
            }

            ViewBag.Veteriner = veteriner;
            return View(new Musaitlik
            {
                VeterinerId = veterinerId,
                Gun = DayOfWeek.Monday,
                BaslangicSaati = veteriner.Klinik!.AcilisSaati,
                BitisSaati = veteriner.Klinik!.KapanisSaati
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle([Bind("VeterinerId,Gun,BaslangicSaati,BitisSaati")] Musaitlik musaitlik)
        {
            var veteriner = await VeterineriGetir(musaitlik.VeterinerId);
            if (veteriner == null)
            {
                return NotFound();
            }

            await SaatiDenetle(musaitlik, veteriner.Klinik!);

            if (ModelState.IsValid)
            {
                _context.Musaitlikler.Add(musaitlik);
                await _context.SaveChangesAsync();
                TempData["msj"] = "Müsaitlik saati eklendi.";
                return RedirectToAction("Detay", "Veteriner", new { id = musaitlik.VeterinerId });
            }

            ViewBag.Veteriner = veteriner;
            return View(musaitlik);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var musaitlik = await _context.Musaitlikler.FindAsync(id);
            if (musaitlik == null)
            {
                return NotFound();
            }

            _context.Musaitlikler.Remove(musaitlik);
            await _context.SaveChangesAsync();
            TempData["msj"] = "Müsaitlik saati silindi.";
            return RedirectToAction("Detay", "Veteriner", new { id = musaitlik.VeterinerId });
        }

        private async Task<Veteriner?> VeterineriGetir(int id)
        {
            return await _context.Veterinerler
                .Include(v => v.Klinik)
                .FirstOrDefaultAsync(v => v.Id == id);
        }

        // Sunucu tarafı ek kontroller
        private async Task SaatiDenetle(Musaitlik musaitlik, Klinik klinik)
        {
            if (!Enum.IsDefined(musaitlik.Gun))
            {
                ModelState.AddModelError("Gun", "Geçerli bir gün seçiniz.");
            }

            if (musaitlik.BitisSaati <= musaitlik.BaslangicSaati)
            {
                ModelState.AddModelError("BitisSaati", "Bitiş saati başlangıç saatinden sonra olmalıdır.");
                return;
            }

            if (musaitlik.BaslangicSaati < klinik.AcilisSaati || musaitlik.BitisSaati > klinik.KapanisSaati)
            {
                ModelState.AddModelError("", "Saatler kliniğin çalışma saatleri (" +
                    klinik.AcilisSaati.ToString("HH:mm") + " - " + klinik.KapanisSaati.ToString("HH:mm") +
                    ") içinde olmalıdır.");
            }

            // İki aralık, biri diğeri bitmeden başlıyorsa çakışır
            var ayniGun = await _context.Musaitlikler
                .Where(m => m.VeterinerId == musaitlik.VeterinerId && m.Gun == musaitlik.Gun)
                .ToListAsync();
            if (ayniGun.Any(m => musaitlik.BaslangicSaati < m.BitisSaati && m.BaslangicSaati < musaitlik.BitisSaati))
            {
                ModelState.AddModelError("", "Bu gün için çakışan bir saat aralığı zaten var.");
            }
        }
    }
}
