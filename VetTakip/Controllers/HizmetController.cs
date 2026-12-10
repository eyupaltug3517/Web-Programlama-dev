using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetTakip.Data;
using VetTakip.Models;

namespace VetTakip.Controllers
{
    // Klinikte verilen hizmetler (muayene, aşı, tıraş...). Yalnız Admin girebilir.
    [Authorize(Roles = Roller.Admin)]
    public class HizmetController : Controller
    {
        private readonly VetTakipDbContext _context;

        public HizmetController(VetTakipDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // Include: hizmetin kliniğini de getirir (tabloda klinik adı yazılacak)
            var hizmetler = await _context.Hizmetler
                .Include(h => h.Klinik)
                .OrderBy(h => h.Klinik!.Ad).ThenBy(h => h.Ad)
                .ToListAsync();
            return View(hizmetler);
        }

        public async Task<IActionResult> Ekle()
        {
            await KlinikListesiHazirla(null);
            return View(new Hizmet { SureDakika = 30 });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle([Bind("Ad,Aciklama,SureDakika,Ucret,KlinikId")] Hizmet hizmet)
        {
            await HizmetiDenetle(hizmet);

            if (ModelState.IsValid)
            {
                _context.Hizmetler.Add(hizmet);
                await _context.SaveChangesAsync();
                TempData["msj"] = hizmet.Ad + " eklendi.";
                return RedirectToAction("Index");
            }

            await KlinikListesiHazirla(hizmet.KlinikId);
            return View(hizmet);
        }

        public async Task<IActionResult> Duzenle(int id)
        {
            var hizmet = await _context.Hizmetler.FindAsync(id);
            if (hizmet == null)
            {
                return NotFound();
            }
            await KlinikListesiHazirla(hizmet.KlinikId);
            return View(hizmet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, [Bind("Id,Ad,Aciklama,SureDakika,Ucret,KlinikId")] Hizmet hizmet)
        {
            if (id != hizmet.Id || !await _context.Hizmetler.AnyAsync(h => h.Id == id))
            {
                return NotFound();
            }

            await HizmetiDenetle(hizmet);

            if (ModelState.IsValid)
            {
                _context.Hizmetler.Update(hizmet);
                await _context.SaveChangesAsync();
                TempData["msj"] = hizmet.Ad + " güncellendi.";
                return RedirectToAction("Index");
            }

            await KlinikListesiHazirla(hizmet.KlinikId);
            return View(hizmet);
        }

        public async Task<IActionResult> Sil(int id)
        {
            var hizmet = await _context.Hizmetler
                .Include(h => h.Klinik)
                .FirstOrDefaultAsync(h => h.Id == id);
            if (hizmet == null)
            {
                return NotFound();
            }
            return View(hizmet);
        }

        [HttpPost, ActionName("Sil")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SilOnay(int id)
        {
            var hizmet = await _context.Hizmetler.FindAsync(id);
            if (hizmet == null)
            {
                return NotFound();
            }

            // Randevu geçmişi bozulmasın: randevusu olan hizmet silinmez.
            if (await _context.Randevular.AnyAsync(r => r.HizmetId == id))
            {
                TempData["msj"] = hizmet.Ad + " silinemedi: bu hizmete ait randevular var.";
                return RedirectToAction("Index");
            }

            _context.Hizmetler.Remove(hizmet);
            await _context.SaveChangesAsync();
            TempData["msj"] = hizmet.Ad + " silindi.";
            return RedirectToAction("Index");
        }

        // Sunucu tarafı ek kontroller
        private async Task HizmetiDenetle(Hizmet hizmet)
        {
            // Formdaki seçim değiştirilip olmayan bir klinik gönderilmiş olabilir.
            if (!await _context.Klinikler.AnyAsync(k => k.Id == hizmet.KlinikId))
            {
                ModelState.AddModelError("KlinikId", "Geçerli bir klinik seçiniz.");
            }

            // Veterinerler yalnız kendi kliniğinin hizmetini verebildiği için,
            // seçilmiş bir hizmet başka kliniğe taşınamaz.
            bool tasinamaz = await _context.Hizmetler.AnyAsync(h =>
                h.Id == hizmet.Id && h.KlinikId != hizmet.KlinikId && h.Veterinerler.Any());
            if (tasinamaz)
            {
                ModelState.AddModelError("KlinikId", "Bu hizmeti veren veterinerler olduğu için kliniği değiştirilemez.");
            }

            // Aynı klinikte aynı adla ikinci hizmet olmasın
            bool ayniAdVar = await _context.Hizmetler.AnyAsync(h =>
                h.KlinikId == hizmet.KlinikId && h.Ad == hizmet.Ad && h.Id != hizmet.Id);
            if (ayniAdVar)
            {
                ModelState.AddModelError("Ad", "Bu klinikte aynı adla bir hizmet zaten var.");
            }
        }

        // Açılır liste (select) için klinikler
        private async Task KlinikListesiHazirla(int? seciliId)
        {
            var klinikler = await _context.Klinikler.OrderBy(k => k.Ad).ToListAsync();
            ViewBag.Klinikler = new SelectList(klinikler, "Id", "Ad", seciliId);
        }
    }
}
