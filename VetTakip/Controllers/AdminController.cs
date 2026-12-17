using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetTakip.Data;
using VetTakip.Models;

namespace VetTakip.Controllers
{
    // Admin paneli: özet sayılar, onay bekleyen randevular ve yönetim sayfalarının bağlantıları.
    [Authorize(Roles = Roller.Admin)]
    public class AdminController : Controller
    {
        private readonly VetTakipDbContext _context;

        public AdminController(VetTakipDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // Üstteki kartlarda görünen sayılar
            ViewBag.KullaniciSayisi = await _context.Users.CountAsync();
            ViewBag.VeterinerSayisi = await _context.Veterinerler.CountAsync();
            ViewBag.HayvanSayisi = await _context.EvcilHayvanlar.CountAsync();
            ViewBag.RandevuSayisi = await _context.Randevular.CountAsync();

            // Onay bekleyen randevular, en yakın tarihli en üstte.
            // Include: tabloda adları yazılacak hayvan, hizmet ve veteriner de gelsin
            var bekleyenler = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .Where(r => r.Durum == RandevuDurumu.Bekliyor)
                .OrderBy(r => r.BaslangicZamani)
                .ToListAsync();

            return View(bekleyenler);
        }
    }
}
