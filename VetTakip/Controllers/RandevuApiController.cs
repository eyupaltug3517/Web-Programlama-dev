using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetTakip.Data;
using VetTakip.Models;
using VetTakip.Servisler;

namespace VetTakip.Controllers
{
    // REST API: randevular. Giriş çerezi gerekir.
    // Giriş yoksa 401, rolü uymuyorsa 403 döner (API'de giriş sayfasına yönlendirme yapılmaz).
    [ApiController]
    [Route("api/randevular")]
    [Authorize(Roles = Roller.Sahip + "," + Roller.Veteriner + "," + Roller.Admin)]
    public class RandevuApiController : ControllerBase
    {
        private readonly VetTakipDbContext _context;
        private readonly UserManager<Kullanici> _userManager;
        private readonly RandevuServisi _randevuServisi;

        public RandevuApiController(VetTakipDbContext context, UserManager<Kullanici> userManager, RandevuServisi randevuServisi)
        {
            _context = context;
            _userManager = userManager;
            _randevuServisi = randevuServisi;
        }

        // GET api/randevular?durum=Bekliyor&baslangic=2026-12-01&bitis=2026-12-31
        [HttpGet]
        public async Task<ActionResult<List<RandevuDto>>> Listele(RandevuDurumu? durum, DateOnly? baslangic, DateOnly? bitis)
        {
            var sorgu = ErisilebilirRandevular();

            // LINQ filtreleri: yalnız verilenler uygulanır
            if (durum != null)
            {
                sorgu = sorgu.Where(r => r.Durum == durum);
            }
            if (baslangic != null)
            {
                var ilkAn = baslangic.Value.ToDateTime(TimeOnly.MinValue);
                sorgu = sorgu.Where(r => r.BaslangicZamani >= ilkAn);
            }
            if (bitis != null)
            {
                // bitiş gününün tamamı dahil olsun diye ertesi günün başına kadar
                var sonAn = bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
                sorgu = sorgu.Where(r => r.BaslangicZamani < sonAn);
            }

            var liste = await DtoyaCevir(sorgu.OrderByDescending(r => r.BaslangicZamani)).ToListAsync();
            return Ok(liste); // 200
        }

        // GET api/randevular/5
        [HttpGet("{id}")]
        public async Task<ActionResult<RandevuDto>> Getir(int id)
        {
            var randevu = await DtoyaCevir(ErisilebilirRandevular().Where(r => r.Id == id)).FirstOrDefaultAsync();
            if (randevu == null)
            {
                return NotFound(); // 404: yok ya da başkasının
            }
            return Ok(randevu);
        }

        // POST api/randevular  (gövde JSON: RandevuOlusturDto)
        // Kurallar randevu sayfasıyla aynı serviste denetlenir.
        [HttpPost]
        [Authorize(Roles = Roller.Sahip + "," + Roller.Admin)]
        public async Task<ActionResult<RandevuDto>> Olustur(RandevuOlusturDto dto)
        {
            // [ApiController] model hatalarında buraya gelmeden 400 döndürür;
            // yine de ders tarzına uygun olarak açıkça denetliyoruz.
            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState); // 400
            }

            // Sahip yalnız kendi hayvanına randevu alabilir
            var kullaniciId = _userManager.GetUserId(User);
            bool admin = User.IsInRole(Roller.Admin);
            bool hayvanUygun = await _context.EvcilHayvanlar.AnyAsync(e =>
                e.Id == dto.EvcilHayvanId && (admin || e.SahipId == kullaniciId));
            if (!hayvanUygun)
            {
                return BadRequest("Geçerli bir evcil hayvan seçiniz."); // 400
            }

            var randevu = new Randevu
            {
                EvcilHayvanId = dto.EvcilHayvanId,
                VeterinerId = dto.VeterinerId,
                HizmetId = dto.HizmetId,
                BaslangicZamani = dto.BaslangicZamani!.Value,
                Aciklama = dto.Aciklama
            };

            var hata = await _randevuServisi.Kaydet(randevu);
            if (hata != null)
            {
                return BadRequest(hata); // 400: çakışma, çalışma saati dışı vb.
            }

            // 201 Created: yeni kaydın adresi (Location başlığı) ve kendisi döner
            var sonuc = await DtoyaCevir(_context.Randevular.Where(r => r.Id == randevu.Id)).FirstAsync();
            return CreatedAtAction(nameof(Getir), new { id = randevu.Id }, sonuc);
        }

        // RandevuController'daki erişim kuralının aynısı:
        // Admin hepsini, sahip kendi hayvanlarının, veteriner kendisine alınan randevuları görür.
        private IQueryable<Randevu> ErisilebilirRandevular()
        {
            if (User.IsInRole(Roller.Admin))
            {
                return _context.Randevular;
            }
            var kullaniciId = _userManager.GetUserId(User);
            return _context.Randevular.Where(r =>
                r.EvcilHayvan!.SahipId == kullaniciId || r.Veteriner!.KullaniciId == kullaniciId);
        }

        private IQueryable<RandevuDto> DtoyaCevir(IQueryable<Randevu> sorgu)
        {
            return sorgu.Select(r => new RandevuDto
            {
                Id = r.Id,
                BaslangicZamani = r.BaslangicZamani,
                BitisZamani = r.BitisZamani,
                Durum = r.Durum.ToString(),
                HayvanAdi = r.EvcilHayvan!.Ad,
                HizmetAdi = r.Hizmet!.Ad,
                VeterinerAdi = r.Veteriner!.Ad + " " + r.Veteriner.Soyad,
                Ucret = r.Ucret
            });
        }
    }
}
