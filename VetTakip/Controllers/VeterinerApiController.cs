using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetTakip.Data;
using VetTakip.Models;
using VetTakip.Servisler;

namespace VetTakip.Controllers
{
    // REST API: veterinerler ve uygun saatleri. Sayfa değil JSON döndürür.
    // Herkese açık bilgi olduğu için giriş istemez.
    // [ApiController]: model hatası olursa action'a girmeden otomatik 400 döner.
    [ApiController]
    [Route("api/veterinerler")]
    public class VeterinerApiController : ControllerBase
    {
        private readonly VetTakipDbContext _context;
        private readonly RandevuServisi _randevuServisi;

        public VeterinerApiController(VetTakipDbContext context, RandevuServisi randevuServisi)
        {
            _context = context;
            _randevuServisi = randevuServisi;
        }

        // GET api/veterinerler?klinikId=1&hizmetId=2&uzmanlikId=3
        // Filtreler isteğe bağlıdır; verilmeyen filtre uygulanmaz.
        [HttpGet]
        public async Task<ActionResult<List<VeterinerDto>>> Listele(int? klinikId, int? hizmetId, int? uzmanlikId)
        {
            var sorgu = _context.Veterinerler.AsQueryable();

            // LINQ ile filtreleme: her Where sorguya bir koşul ekler, SQL'e çevrilip veritabanında çalışır
            if (klinikId != null)
            {
                sorgu = sorgu.Where(v => v.KlinikId == klinikId);
            }
            if (hizmetId != null)
            {
                sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));
            }
            if (uzmanlikId != null)
            {
                sorgu = sorgu.Where(v => v.Uzmanliklar.Any(u => u.Id == uzmanlikId));
            }

            var liste = await DtoyaCevir(sorgu.OrderBy(v => v.Ad).ThenBy(v => v.Soyad)).ToListAsync();
            return Ok(liste); // 200
        }

        // GET api/veterinerler/5
        [HttpGet("{id}")]
        public async Task<ActionResult<VeterinerDto>> Getir(int id)
        {
            var veteriner = await DtoyaCevir(_context.Veterinerler.Where(v => v.Id == id)).FirstOrDefaultAsync();
            if (veteriner == null)
            {
                return NotFound(); // 404
            }
            return Ok(veteriner);
        }

        // GET api/veterinerler/5/uygunsaatler?hizmetId=2&tarih=2026-12-20
        // Randevu sayfasıyla aynı servisi kullanır, kurallar tek yerde.
        [HttpGet("{id}/uygunsaatler")]
        public async Task<ActionResult<List<string>>> UygunSaatler(int id, int hizmetId, DateOnly? tarih)
        {
            if (tarih == null)
            {
                return BadRequest("Tarih zorunludur (ör. 2026-12-20)."); // 400
            }

            var veteriner = await _context.Veterinerler.Include(v => v.Hizmetler).FirstOrDefaultAsync(v => v.Id == id);
            if (veteriner == null)
            {
                return NotFound(); // 404
            }
            if (!veteriner.Hizmetler.Any(h => h.Id == hizmetId))
            {
                return BadRequest("Veteriner bu hizmeti vermiyor.");
            }

            var saatler = await _randevuServisi.UygunSaatler(id, hizmetId, tarih.Value);
            return Ok(saatler.Select(s => s.ToString("HH:mm")).ToList());
        }

        // Veteriner sorgusunu DTO'ya çevirir. Select de SQL'e çevrilir;
        // yalnız gereken sütunlar okunur, Include gerekmez.
        private IQueryable<VeterinerDto> DtoyaCevir(IQueryable<Veteriner> sorgu)
        {
            return sorgu.Select(v => new VeterinerDto
            {
                Id = v.Id,
                AdSoyad = v.Ad + " " + v.Soyad,
                Telefon = v.Telefon,
                KlinikAdi = v.Klinik!.Ad,
                Uzmanliklar = v.Uzmanliklar.Select(u => u.Ad).ToList(),
                Hizmetler = v.Hizmetler.Select(h => h.Ad).ToList()
            });
        }
    }
}
