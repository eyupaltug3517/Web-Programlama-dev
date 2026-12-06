using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetTakip.Data;
using VetTakip.Models;

namespace VetTakip.Controllers
{
    // Veteriner uzmanlık alanları (cerrahi, dahiliye...). Yalnız Admin girebilir.
    [Authorize(Roles = Roller.Admin)]
    public class UzmanlikController : Controller
    {
        private readonly VetTakipDbContext _context;

        public UzmanlikController(VetTakipDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var uzmanliklar = await _context.Uzmanliklar.OrderBy(u => u.Ad).ToListAsync();
            return View(uzmanliklar);
        }

        public IActionResult Ekle()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle([Bind("Ad")] Uzmanlik uzmanlik)
        {
            await AyniAdDenetle(uzmanlik);

            if (ModelState.IsValid)
            {
                _context.Uzmanliklar.Add(uzmanlik);
                await _context.SaveChangesAsync();
                TempData["msj"] = uzmanlik.Ad + " eklendi.";
                return RedirectToAction("Index");
            }
            return View(uzmanlik);
        }

        public async Task<IActionResult> Duzenle(int id)
        {
            var uzmanlik = await _context.Uzmanliklar.FindAsync(id);
            if (uzmanlik == null)
            {
                return NotFound();
            }
            return View(uzmanlik);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, [Bind("Id,Ad")] Uzmanlik uzmanlik)
        {
            if (id != uzmanlik.Id || !await _context.Uzmanliklar.AnyAsync(u => u.Id == id))
            {
                return NotFound();
            }

            await AyniAdDenetle(uzmanlik);

            if (ModelState.IsValid)
            {
                _context.Uzmanliklar.Update(uzmanlik);
                await _context.SaveChangesAsync();
                TempData["msj"] = uzmanlik.Ad + " güncellendi.";
                return RedirectToAction("Index");
            }
            return View(uzmanlik);
        }

        public async Task<IActionResult> Sil(int id)
        {
            var uzmanlik = await _context.Uzmanliklar.FindAsync(id);
            if (uzmanlik == null)
            {
                return NotFound();
            }
            return View(uzmanlik);
        }

        [HttpPost, ActionName("Sil")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SilOnay(int id)
        {
            var uzmanlik = await _context.Uzmanliklar.FindAsync(id);
            if (uzmanlik == null)
            {
                return NotFound();
            }

            // Çoka çok ara tablodaki satırlar kendiliğinden silinir;
            // veteriner kayıtları kalır, yalnız bu uzmanlık onlardan düşer.
            _context.Uzmanliklar.Remove(uzmanlik);
            await _context.SaveChangesAsync();
            TempData["msj"] = uzmanlik.Ad + " silindi.";
            return RedirectToAction("Index");
        }

        // Sunucu tarafı ek kontrol: aynı adla ikinci uzmanlık olmasın
        private async Task AyniAdDenetle(Uzmanlik uzmanlik)
        {
            if (await _context.Uzmanliklar.AnyAsync(u => u.Ad == uzmanlik.Ad && u.Id != uzmanlik.Id))
            {
                ModelState.AddModelError("Ad", "Bu uzmanlık zaten kayıtlı.");
            }
        }
    }
}
