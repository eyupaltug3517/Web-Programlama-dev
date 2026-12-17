using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetTakip.Data;
using VetTakip.Models;
using VetTakip.Servisler;

namespace VetTakip.Controllers
{
    // Evcil hayvan ekleme, listeleme, düzenleme ve silme.
    // Sahip yalnız kendi hayvanlarını görür; Admin hepsini görür.
    [Authorize(Roles = Roller.Sahip + "," + Roller.Admin)]
    public class EvcilHayvanController : Controller
    {
        private readonly VetTakipDbContext _context;
        private readonly UserManager<Kullanici> _userManager;
        private readonly IWebHostEnvironment _ortam;
        private readonly AsiServisi _asiServisi;

        // Fotoğraf kuralları
        private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long EnBuyukBoyut = 2 * 1024 * 1024; // 2 MB

        public EvcilHayvanController(VetTakipDbContext context, UserManager<Kullanici> userManager, IWebHostEnvironment ortam, AsiServisi asiServisi)
        {
            _context = context;
            _userManager = userManager;
            _ortam = ortam;
            _asiServisi = asiServisi;
        }

        public async Task<IActionResult> Index()
        {
            var hayvanlar = await ErisilebilirHayvanlar()
                .Include(e => e.Sahip)
                .OrderBy(e => e.Ad)
                .ToListAsync();
            return View(hayvanlar);
        }

        // Hayvan bilgileri ve aşı kayıtları
        public async Task<IActionResult> Detay(int id)
        {
            var hayvan = await ErisilebilirHayvanlar()
                .Include(e => e.Sahip)
                .FirstOrDefaultAsync(e => e.Id == id);
            if (hayvan == null)
            {
                return NotFound();
            }
            hayvan.AsiKayitlari = await _asiServisi.HayvaninAsilari(id);
            return View(hayvan);
        }

        // Hayvanı yalnız sahibi ekler (Admin'in kendi hayvanı olmaz).
        [Authorize(Roles = Roller.Sahip)]
        public IActionResult Ekle()
        {
            return View(new EvcilHayvan());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roller.Sahip)]
        public async Task<IActionResult> Ekle([Bind("Ad,Tur,Cins,DogumTarihi,Kilo")] EvcilHayvan hayvan, IFormFile? fotograf)
        {
            HayvaniDenetle(hayvan);
            FotografiDenetle(fotograf);

            if (ModelState.IsValid)
            {
                // Sahip formdan değil, giriş yapan kullanıcıdan gelir.
                hayvan.SahipId = _userManager.GetUserId(User)!;

                if (fotograf != null)
                {
                    hayvan.FotografYolu = await FotografiKaydet(fotograf);
                }

                _context.EvcilHayvanlar.Add(hayvan);
                await _context.SaveChangesAsync();
                TempData["msj"] = hayvan.Ad + " eklendi.";
                return RedirectToAction("Detay", new { id = hayvan.Id });
            }
            return View(hayvan);
        }

        public async Task<IActionResult> Duzenle(int id)
        {
            var hayvan = await ErisilebilirHayvanlar().FirstOrDefaultAsync(e => e.Id == id);
            if (hayvan == null)
            {
                return NotFound();
            }
            return View(hayvan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, [Bind("Id,Ad,Tur,Cins,DogumTarihi,Kilo")] EvcilHayvan hayvan, IFormFile? fotograf)
        {
            // Başkasının hayvanının id'si gönderilse bile bulunamaz.
            var mevcut = await ErisilebilirHayvanlar().FirstOrDefaultAsync(e => e.Id == id);
            if (id != hayvan.Id || mevcut == null)
            {
                return NotFound();
            }

            HayvaniDenetle(hayvan);
            FotografiDenetle(fotograf);

            if (ModelState.IsValid)
            {
                // Sahip ve fotoğraf yolu formdan gelmez; yalnız izin verilen alanlar kopyalanır.
                mevcut.Ad = hayvan.Ad;
                mevcut.Tur = hayvan.Tur;
                mevcut.Cins = hayvan.Cins;
                mevcut.DogumTarihi = hayvan.DogumTarihi;
                mevcut.Kilo = hayvan.Kilo;

                if (fotograf != null)
                {
                    FotografiSil(mevcut.FotografYolu);
                    mevcut.FotografYolu = await FotografiKaydet(fotograf);
                }

                await _context.SaveChangesAsync();
                TempData["msj"] = mevcut.Ad + " güncellendi.";
                return RedirectToAction("Detay", new { id = mevcut.Id });
            }

            // Form tekrar gösterilirken eski fotoğraf görünsün
            hayvan.FotografYolu = mevcut.FotografYolu;
            return View(hayvan);
        }

        // Silmeden önce onay sayfası
        public async Task<IActionResult> Sil(int id)
        {
            var hayvan = await ErisilebilirHayvanlar().FirstOrDefaultAsync(e => e.Id == id);
            if (hayvan == null)
            {
                return NotFound();
            }
            return View(hayvan);
        }

        [HttpPost, ActionName("Sil")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SilOnay(int id)
        {
            var hayvan = await ErisilebilirHayvanlar().FirstOrDefaultAsync(e => e.Id == id);
            if (hayvan == null)
            {
                return NotFound();
            }

            // Randevu geçmişi kaybolmasın diye randevusu olan hayvan silinmez.
            if (await _context.Randevular.AnyAsync(r => r.EvcilHayvanId == id))
            {
                TempData["msj"] = hayvan.Ad + " silinemedi: bu hayvanın randevu kaydı var.";
                return RedirectToAction("Index");
            }

            // Aşı kayıtları Cascade ile birlikte silinir.
            _context.EvcilHayvanlar.Remove(hayvan);
            await _context.SaveChangesAsync();
            FotografiSil(hayvan.FotografYolu);

            TempData["msj"] = hayvan.Ad + " silindi.";
            return RedirectToAction("Index");
        }

        // Sahiplik denetimi: Admin tüm hayvanları, diğerleri yalnız kendi hayvanlarını görür.
        // Bütün action'lar hayvanı bu sorgu üzerinden aradığı için başkasının kaydı açılmaz.
        private IQueryable<EvcilHayvan> ErisilebilirHayvanlar()
        {
            if (User.IsInRole(Roller.Admin))
            {
                return _context.EvcilHayvanlar;
            }
            var kullaniciId = _userManager.GetUserId(User);
            return _context.EvcilHayvanlar.Where(e => e.SahipId == kullaniciId);
        }

        // Sunucu tarafı ek kontrol: doğum tarihi ileride olamaz
        private void HayvaniDenetle(EvcilHayvan hayvan)
        {
            if (hayvan.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
            {
                ModelState.AddModelError("DogumTarihi", "Doğum tarihi bugünden sonra olamaz.");
            }
        }

        // Fotoğraf isteğe bağlı; seçildiyse uzantı ve boyutu denetlenir.
        private void FotografiDenetle(IFormFile? fotograf)
        {
            if (fotograf == null)
            {
                return;
            }

            var uzanti = Path.GetExtension(fotograf.FileName).ToLowerInvariant();
            if (!IzinliUzantilar.Contains(uzanti) || !fotograf.ContentType.StartsWith("image/"))
            {
                ModelState.AddModelError("fotograf", "Yalnız jpg, jpeg, png veya webp resim yüklenebilir.");
            }
            else if (fotograf.Length > EnBuyukBoyut)
            {
                ModelState.AddModelError("fotograf", "Fotoğraf en fazla 2 MB olabilir.");
            }
        }

        // Dosya wwwroot/uploads/hayvanlar klasörüne rastgele bir adla kaydedilir.
        // Kullanıcının verdiği dosya adı kullanılmaz (aynı ad çakışması ve "../" gibi yollar olmasın).
        private async Task<string> FotografiKaydet(IFormFile fotograf)
        {
            var klasor = Path.Combine(_ortam.WebRootPath, "uploads", "hayvanlar");
            Directory.CreateDirectory(klasor);

            var dosyaAdi = Guid.NewGuid().ToString() + Path.GetExtension(fotograf.FileName).ToLowerInvariant();
            using (var akis = new FileStream(Path.Combine(klasor, dosyaAdi), FileMode.Create))
            {
                await fotograf.CopyToAsync(akis);
            }
            return "/uploads/hayvanlar/" + dosyaAdi;
        }

        private void FotografiSil(string? yol)
        {
            if (string.IsNullOrEmpty(yol))
            {
                return;
            }
            var tamYol = Path.Combine(_ortam.WebRootPath, yol.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(tamYol))
            {
                System.IO.File.Delete(tamYol);
            }
        }
    }
}
