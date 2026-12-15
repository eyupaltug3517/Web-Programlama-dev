using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetTakip.Data;
using VetTakip.Models;

namespace VetTakip.Controllers
{
    // REST API: raporlar. Yalnız Admin.
    [ApiController]
    [Route("api/raporlar")]
    [Authorize(Roles = Roller.Admin)]
    public class RaporApiController : ControllerBase
    {
        private readonly VetTakipDbContext _context;

        public RaporApiController(VetTakipDbContext context)
        {
            _context = context;
        }

        // GET api/raporlar/hizmetciro?baslangic=2026-12-01&bitis=2026-12-31
        // Her hizmetin tamamlanan randevu sayısı ve toplam cirosu.
        // Ciro, randevu alındığı andaki ücretten (Randevu.Ucret) hesaplanır.
        [HttpGet("hizmetciro")]
        public async Task<ActionResult<List<HizmetCiroDto>>> HizmetCiro(DateOnly? baslangic, DateOnly? bitis)
        {
            if (baslangic != null && bitis != null && baslangic > bitis)
            {
                return BadRequest("Başlangıç tarihi bitiş tarihinden sonra olamaz."); // 400
            }

            // Yalnız tamamlanan (muayenesi yapılmış) randevular ciroya girer
            var sorgu = _context.Randevular.Where(r => r.Durum == RandevuDurumu.Tamamlandi);
            if (baslangic != null)
            {
                var ilkAn = baslangic.Value.ToDateTime(TimeOnly.MinValue);
                sorgu = sorgu.Where(r => r.BaslangicZamani >= ilkAn);
            }
            if (bitis != null)
            {
                var sonAn = bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
                sorgu = sorgu.Where(r => r.BaslangicZamani < sonAn);
            }

            // SQLite decimal sütunda Sum yapamadığı için satırlar önce belleğe alınır,
            // gruplama ve toplama bellekte (LINQ to Objects) yapılır.
            var randevular = await sorgu
                .Select(r => new { HizmetAdi = r.Hizmet!.Ad, KlinikAdi = r.Hizmet.Klinik!.Ad, r.HizmetId, r.Ucret })
                .ToListAsync();

            var rapor = randevular
                .GroupBy(r => new { r.HizmetId, r.HizmetAdi, r.KlinikAdi })
                .Select(g => new HizmetCiroDto
                {
                    HizmetAdi = g.Key.HizmetAdi,
                    KlinikAdi = g.Key.KlinikAdi,
                    RandevuSayisi = g.Count(),
                    ToplamCiro = g.Sum(r => r.Ucret)
                })
                .OrderByDescending(s => s.ToplamCiro)
                .ToList();

            return Ok(rapor); // 200 (hiç randevu yoksa boş liste)
        }
    }
}
