using Microsoft.EntityFrameworkCore;
using VetTakip.Data;
using VetTakip.Models;

namespace VetTakip.Servisler
{
    // Randevu kuralları tek yerde dursun diye controller'dan ayrıldı.
    // Uygun saatleri bulur ve randevuyu kuralları denetleyerek kaydeder.
    public class RandevuServisi
    {
        private const int SaatAraligi = 15;   // uygun saatler 15 dakikada bir listelenir
        private const int EnFazlaGun = 90;    // en fazla 90 gün sonrasına randevu alınır

        private readonly VetTakipDbContext _context;

        public RandevuServisi(VetTakipDbContext context)
        {
            _context = context;
        }

        // Veterinerin o gün, seçilen hizmet için boş olan başlangıç saatleri.
        // haricRandevuId: düzenlenen randevu kendi saatini dolu göstermesin diye.
        public async Task<List<TimeOnly>> UygunSaatler(int veterinerId, int hizmetId, DateOnly tarih, int haricRandevuId = 0)
        {
            var saatler = new List<TimeOnly>();

            var veteriner = await VeterineriGetir(veterinerId);
            var hizmet = veteriner?.Hizmetler.FirstOrDefault(h => h.Id == hizmetId);
            if (veteriner == null || hizmet == null || !TarihUygun(tarih))
            {
                return saatler;
            }

            // Veterinerin o günkü dolu randevuları
            var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
            var gunSonu = tarih.ToDateTime(TimeOnly.MaxValue);
            var doluRandevular = await GecerliRandevular(haricRandevuId)
                .Where(r => r.VeterinerId == veterinerId && r.BaslangicZamani < gunSonu && r.BitisZamani > gunBasi)
                .ToListAsync();

            var calismaSaatleri = veteriner.Musaitlikler
                .Where(m => m.Gun == tarih.DayOfWeek)
                .OrderBy(m => m.BaslangicSaati);
            foreach (var calisma in calismaSaatleri)
            {
                var baslangic = tarih.ToDateTime(calisma.BaslangicSaati);
                var calismaBitisi = tarih.ToDateTime(calisma.BitisSaati);

                // Hizmet, çalışma saati bitmeden tamamlanabilmeli
                while (baslangic.AddMinutes(hizmet.SureDakika) <= calismaBitisi)
                {
                    var bitis = baslangic.AddMinutes(hizmet.SureDakika);
                    bool dolu = doluRandevular.Any(r => baslangic < r.BitisZamani && r.BaslangicZamani < bitis);
                    if (!dolu && baslangic > DateTime.Now)
                    {
                        saatler.Add(TimeOnly.FromDateTime(baslangic));
                    }
                    baslangic = baslangic.AddMinutes(SaatAraligi);
                }
            }

            return saatler;
        }

        // Yeni randevuyu ekler ya da var olanı günceller.
        // Başarılıysa null, değilse kullanıcıya gösterilecek hata mesajını döndürür.
        public async Task<string?> Kaydet(Randevu randevu)
        {
            // Denetim ve kayıt aynı transaction içinde: iki kişi aynı anda
            // aynı saati almaya çalışırsa ikincisi birincinin kaydını görür.
            using var islem = await _context.Database.BeginTransactionAsync();

            var hata = await KurallariDenetle(randevu);
            if (hata != null)
            {
                return hata; // Commit edilmediği için hiçbir şey kaydedilmez
            }

            if (randevu.Id == 0)
            {
                _context.Randevular.Add(randevu);
            }
            await _context.SaveChangesAsync();
            await islem.CommitAsync();
            return null;
        }

        private async Task<string?> KurallariDenetle(Randevu randevu)
        {
            var veteriner = await VeterineriGetir(randevu.VeterinerId);
            if (veteriner == null)
            {
                return "Geçerli bir veteriner seçiniz.";
            }

            var hizmet = veteriner.Hizmetler.FirstOrDefault(h => h.Id == randevu.HizmetId);
            if (hizmet == null)
            {
                return "Seçilen veteriner bu hizmeti vermiyor.";
            }

            var tarih = DateOnly.FromDateTime(randevu.BaslangicZamani);
            if (randevu.BaslangicZamani <= DateTime.Now || !TarihUygun(tarih))
            {
                return "Randevu ileri bir zamanda ve en fazla " + EnFazlaGun + " gün sonrasında olmalıdır.";
            }

            // Bitiş zamanı ve ücret formdan değil, hizmetten gelir
            var baslangic = randevu.BaslangicZamani;
            var bitis = baslangic.AddMinutes(hizmet.SureDakika);
            randevu.BitisZamani = bitis;
            randevu.Ucret = hizmet.Ucret;

            // Randevunun tamamı veterinerin bir çalışma aralığına sığmalı
            bool calisiyor = veteriner.Musaitlikler.Any(m =>
                m.Gun == tarih.DayOfWeek &&
                tarih.ToDateTime(m.BaslangicSaati) <= baslangic &&
                bitis <= tarih.ToDateTime(m.BitisSaati));
            if (!calisiyor)
            {
                return "Veteriner bu saatte çalışmıyor ya da hizmet süresi çalışma saatine sığmıyor.";
            }

            // Çakışma: iki randevudan her biri, diğeri bitmeden başlıyorsa çakışırlar
            var cakisanlar = GecerliRandevular(randevu.Id)
                .Where(r => baslangic < r.BitisZamani && r.BaslangicZamani < bitis);

            if (await cakisanlar.AnyAsync(r => r.VeterinerId == randevu.VeterinerId))
            {
                return "Veterinerin bu saatte başka bir randevusu var.";
            }
            if (await cakisanlar.AnyAsync(r => r.EvcilHayvanId == randevu.EvcilHayvanId))
            {
                return "Bu hayvanın aynı saatte başka bir randevusu var.";
            }

            return null;
        }

        // Reddedilen ve iptal edilen randevular saati doldurmaz
        private IQueryable<Randevu> GecerliRandevular(int haricRandevuId)
        {
            return _context.Randevular.Where(r =>
                r.Id != haricRandevuId &&
                r.Durum != RandevuDurumu.Reddedildi &&
                r.Durum != RandevuDurumu.IptalEdildi);
        }

        private async Task<Veteriner?> VeterineriGetir(int id)
        {
            return await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .Include(v => v.Musaitlikler)
                .AsSplitQuery()
                .FirstOrDefaultAsync(v => v.Id == id);
        }

        private bool TarihUygun(DateOnly tarih)
        {
            var bugun = DateOnly.FromDateTime(DateTime.Today);
            return tarih >= bugun && tarih <= bugun.AddDays(EnFazlaGun);
        }
    }
}
