using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetTakip.Data;
using VetTakip.Models;

namespace VetTakip.Controllers
{
    // Veteriner kayıtları, uzmanlık ve hizmet seçimi. Yalnız Admin girebilir.
    [Authorize(Roles = Roller.Admin)]
    public class VeterinerController : Controller
    {
        private readonly VetTakipDbContext _context;
        private readonly UserManager<Kullanici> _userManager;

        public VeterinerController(VetTakipDbContext context, UserManager<Kullanici> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var veterinerler = await _context.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.Uzmanliklar)
                .OrderBy(v => v.Ad).ThenBy(v => v.Soyad)
                .ToListAsync();
            return View(veterinerler);
        }

        // Bilgiler, uzmanlıklar, hizmetler ve müsaitlik saatleri
        public async Task<IActionResult> Detay(int id)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.Kullanici)
                .Include(v => v.Uzmanliklar)
                .Include(v => v.Hizmetler)
                .Include(v => v.Musaitlikler)
                .AsSplitQuery() // koleksiyonlar ayrı sorgularla gelir
                .FirstOrDefaultAsync(v => v.Id == id);
            if (veteriner == null)
            {
                return NotFound();
            }
            return View(veteriner);
        }

        public async Task<IActionResult> Ekle()
        {
            var model = new VeterinerViewModel();
            await ListeleriHazirla(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(VeterinerViewModel model)
        {
            model.Id = 0; // yeni kayıt: Id'yi veritabanı verir
            await VeterineriDenetle(model);

            if (ModelState.IsValid)
            {
                var veteriner = new Veteriner();
                await BilgileriAktar(model, veteriner);
                _context.Veterinerler.Add(veteriner);
                await _context.SaveChangesAsync();

                await RolVer(veteriner.KullaniciId);

                TempData["msj"] = veteriner.AdSoyad + " eklendi. Şimdi müsaitlik saatlerini girebilirsiniz.";
                return RedirectToAction("Detay", new { id = veteriner.Id });
            }

            await ListeleriHazirla(model);
            return View(model);
        }

        public async Task<IActionResult> Duzenle(int id)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Uzmanliklar)
                .Include(v => v.Hizmetler)
                .AsSplitQuery()
                .FirstOrDefaultAsync(v => v.Id == id);
            if (veteriner == null)
            {
                return NotFound();
            }

            var model = new VeterinerViewModel
            {
                Id = veteriner.Id,
                Ad = veteriner.Ad,
                Soyad = veteriner.Soyad,
                Telefon = veteriner.Telefon,
                KlinikId = veteriner.KlinikId,
                KullaniciId = veteriner.KullaniciId,
                UzmanlikIdler = veteriner.Uzmanliklar.Select(u => u.Id).ToList(),
                HizmetIdler = veteriner.Hizmetler.Select(h => h.Id).ToList()
            };
            await ListeleriHazirla(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, VeterinerViewModel model)
        {
            // Include: eski seçimler de gelsin ki yenileriyle değiştirilebilsin
            var veteriner = await _context.Veterinerler
                .Include(v => v.Uzmanliklar)
                .Include(v => v.Hizmetler)
                .AsSplitQuery()
                .FirstOrDefaultAsync(v => v.Id == id);
            if (id != model.Id || veteriner == null)
            {
                return NotFound();
            }

            await VeterineriDenetle(model);

            if (ModelState.IsValid)
            {
                var eskiKullaniciId = veteriner.KullaniciId;
                await BilgileriAktar(model, veteriner);
                await _context.SaveChangesAsync();

                // Bağlı hesap değiştiyse rol de yeni hesaba geçer
                if (eskiKullaniciId != veteriner.KullaniciId)
                {
                    await RolAl(eskiKullaniciId);
                    await RolVer(veteriner.KullaniciId);
                }

                TempData["msj"] = veteriner.AdSoyad + " güncellendi.";
                return RedirectToAction("Index");
            }

            await ListeleriHazirla(model);
            return View(model);
        }

        public async Task<IActionResult> Sil(int id)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Klinik)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (veteriner == null)
            {
                return NotFound();
            }
            return View(veteriner);
        }

        [HttpPost, ActionName("Sil")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SilOnay(int id)
        {
            var veteriner = await _context.Veterinerler.FindAsync(id);
            if (veteriner == null)
            {
                return NotFound();
            }

            // Randevu geçmişi bozulmasın: randevusu olan veteriner silinmez.
            if (await _context.Randevular.AnyAsync(r => r.VeterinerId == id))
            {
                TempData["msj"] = veteriner.AdSoyad + " silinemedi: bu veterinere ait randevular var.";
                return RedirectToAction("Index");
            }

            // Müsaitlik saatleri ve seçimler veritabanında birlikte silinir (Cascade)
            _context.Veterinerler.Remove(veteriner);
            await _context.SaveChangesAsync();
            await RolAl(veteriner.KullaniciId);

            TempData["msj"] = veteriner.AdSoyad + " silindi.";
            return RedirectToAction("Index");
        }

        // Formdaki değerleri veritabanı nesnesine yazar
        private async Task BilgileriAktar(VeterinerViewModel model, Veteriner veteriner)
        {
            veteriner.Ad = model.Ad;
            veteriner.Soyad = model.Soyad;
            veteriner.Telefon = model.Telefon;
            veteriner.KlinikId = model.KlinikId;
            veteriner.KullaniciId = model.KullaniciId;

            var uzmanliklar = await _context.Uzmanliklar
                .Where(u => model.UzmanlikIdler.Contains(u.Id))
                .ToListAsync();
            veteriner.Uzmanliklar.Clear();
            foreach (var uzmanlik in uzmanliklar)
            {
                veteriner.Uzmanliklar.Add(uzmanlik);
            }

            var hizmetler = await _context.Hizmetler
                .Where(h => model.HizmetIdler.Contains(h.Id))
                .ToListAsync();
            veteriner.Hizmetler.Clear();
            foreach (var hizmet in hizmetler)
            {
                veteriner.Hizmetler.Add(hizmet);
            }
        }

        // Sunucu tarafı ek kontroller
        private async Task VeterineriDenetle(VeterinerViewModel model)
        {
            var klinik = await _context.Klinikler.FindAsync(model.KlinikId);
            if (klinik == null)
            {
                ModelState.AddModelError("KlinikId", "Geçerli bir klinik seçiniz.");
                return;
            }

            // Veteriner yalnız kendi kliniğinin hizmetlerini verebilir
            int uygunHizmetSayisi = await _context.Hizmetler
                .CountAsync(h => h.KlinikId == model.KlinikId && model.HizmetIdler.Contains(h.Id));
            if (uygunHizmetSayisi != model.HizmetIdler.Count)
            {
                ModelState.AddModelError("HizmetIdler", "Yalnız seçilen kliniğin hizmetleri işaretlenebilir.");
            }

            // Klinik değiştiğinde eski müsaitlik saatleri yeni kliniğin saatlerine sığmalı
            var saatler = await _context.Musaitlikler.Where(m => m.VeterinerId == model.Id).ToListAsync();
            if (saatler.Any(m => m.BaslangicSaati < klinik.AcilisSaati || m.BitisSaati > klinik.KapanisSaati))
            {
                ModelState.AddModelError("KlinikId",
                    "Müsaitlik saatleri bu kliniğin çalışma saatleri dışında. Önce o saatleri silin.");
            }

            // Seçilen hesap listede olmalı (admin ya da başka veterinerin hesabı olamaz)
            if (!string.IsNullOrEmpty(model.KullaniciId))
            {
                var uygunHesaplar = await UygunHesaplar(model.Id);
                if (!uygunHesaplar.Any(k => k.Id == model.KullaniciId))
                {
                    ModelState.AddModelError("KullaniciId", "Bu hesap bir veterinere bağlanamaz.");
                }
            }
        }

        // Admin olmayan ve başka bir veterinere bağlı olmayan hesaplar
        private async Task<List<Kullanici>> UygunHesaplar(int veterinerId)
        {
            var bagliIdler = await _context.Veterinerler
                .Where(v => v.Id != veterinerId && v.KullaniciId != null)
                .Select(v => v.KullaniciId)
                .ToListAsync();
            var adminler = await _userManager.GetUsersInRoleAsync(Roller.Admin);
            var adminIdler = adminler.Select(a => a.Id).ToList();

            return await _context.Users
                .Where(k => !bagliIdler.Contains(k.Id) && !adminIdler.Contains(k.Id))
                .OrderBy(k => k.Ad).ThenBy(k => k.Soyad)
                .ToListAsync();
        }

        // Formdaki açılır listeler ve onay kutuları
        private async Task ListeleriHazirla(VeterinerViewModel model)
        {
            var klinikler = await _context.Klinikler.OrderBy(k => k.Ad).ToListAsync();
            ViewBag.Klinikler = new SelectList(klinikler, "Id", "Ad", model.KlinikId);

            var hesaplar = await UygunHesaplar(model.Id);
            ViewBag.Hesaplar = hesaplar
                .Select(k => new SelectListItem(k.Ad + " " + k.Soyad + " (" + k.Email + ")", k.Id))
                .ToList();

            ViewBag.Uzmanliklar = await _context.Uzmanliklar.OrderBy(u => u.Ad).ToListAsync();
            ViewBag.Hizmetler = await _context.Hizmetler
                .Include(h => h.Klinik)
                .OrderBy(h => h.Klinik!.Ad).ThenBy(h => h.Ad)
                .ToListAsync();
        }

        // Hesaba "Veteriner" rolü verir
        private async Task RolVer(string? kullaniciId)
        {
            if (string.IsNullOrEmpty(kullaniciId))
            {
                return;
            }

            var kullanici = await _userManager.FindByIdAsync(kullaniciId);
            if (kullanici != null && !await _userManager.IsInRoleAsync(kullanici, Roller.Veteriner))
            {
                await _userManager.AddToRoleAsync(kullanici, Roller.Veteriner);
            }
        }

        // Veteriner kaydından ayrılan hesaptan rolü geri alır
        private async Task RolAl(string? kullaniciId)
        {
            if (string.IsNullOrEmpty(kullaniciId))
            {
                return;
            }

            var kullanici = await _userManager.FindByIdAsync(kullaniciId);
            if (kullanici != null && await _userManager.IsInRoleAsync(kullanici, Roller.Veteriner))
            {
                await _userManager.RemoveFromRoleAsync(kullanici, Roller.Veteriner);
            }
        }
    }
}
