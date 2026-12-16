using System.ComponentModel;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VetTakip.Data;
using VetTakip.Models;

namespace VetTakip.Servisler
{
    // MCP sunucusunun araçları. Yapay zekâ istemcisi (ör. Claude) bu metotları adlarıyla çağırır.
    // [McpServerTool] olan her metot bir araçtır; [Description] yazıları yapay zekâya ne işe yaradığını anlatır.
    // Randevu kuralları yeniden yazılmadı: sayfa ve REST API ile aynı RandevuServisi kullanılır.
    [McpServerToolType]
    public class McpAraclari
    {
        private readonly VetTakipDbContext _context;
        private readonly RandevuServisi _randevuServisi;
        private readonly IHttpContextAccessor _httpContextAccessor;

        // Nesne her araç çağrısında yeniden oluşturulur; parametreleri sistem verir (dependency injection)
        public McpAraclari(VetTakipDbContext context, RandevuServisi randevuServisi, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _randevuServisi = randevuServisi;
            _httpContextAccessor = httpContextAccessor;
        }

        [McpServerTool(Name = "uygun_saatler")]
        [Description("Bir veterinerin, seçilen hizmet için verilen gündeki boş randevu saatlerini listeler. Veteriner ve hizmet numaraları /api/veterinerler adresinde görülebilir.")]
        public async Task<string> UygunSaatler(
            [Description("Veterinerin numarası (Id)")] int veterinerId,
            [Description("Hizmetin numarası (Id)")] int hizmetId,
            [Description("Gün, yyyy-MM-dd biçiminde (ör. 2026-12-20)")] DateOnly tarih)
        {
            await KullaniciIdBul(); // anahtar geçerli değilse burada durur

            var saatler = await _randevuServisi.UygunSaatler(veterinerId, hizmetId, tarih);
            if (saatler.Count == 0)
            {
                return "Bu gün için uygun saat yok (veteriner o gün çalışmıyor, hizmeti vermiyor ya da saatler dolu).";
            }
            return "Uygun saatler: " + string.Join(", ", saatler.Select(s => s.ToString("HH:mm")));
        }

        [McpServerTool(Name = "asi_takvimi")]
        [Description("Anahtar sahibinin evcil hayvanlarının aşı kayıtlarını ve sonraki aşı tarihlerini listeler.")]
        public async Task<string> AsiTakvimi()
        {
            string kullaniciId = await KullaniciIdBul();

            // Yalnız bu kullanıcının hayvanlarının aşıları
            var kayitlar = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .Where(a => a.EvcilHayvan!.SahipId == kullaniciId)
                .OrderBy(a => a.EvcilHayvan!.Ad)
                .ThenBy(a => a.UygulamaTarihi)
                .ToListAsync();

            if (kayitlar.Count == 0)
            {
                return "Kayıtlı aşı yok.";
            }

            var satirlar = new List<string>();
            foreach (var a in kayitlar)
            {
                string sonraki = a.SonrakiTarih == null ? "yok" : a.SonrakiTarih.Value.ToString("dd.MM.yyyy");
                satirlar.Add(a.EvcilHayvan!.Ad + " (hayvan no: " + a.EvcilHayvanId + ") - " + a.AsiAdi +
                    ", yapıldı: " + a.UygulamaTarihi.ToString("dd.MM.yyyy") + ", sonraki: " + sonraki);
            }
            return string.Join("\n", satirlar);
        }

        [McpServerTool(Name = "randevu_olustur")]
        [Description("Anahtar sahibinin kendi evcil hayvanı için randevu alır. Randevu onay bekler durumunda oluşur.")]
        public async Task<string> RandevuOlustur(
            [Description("Evcil hayvanın numarası (Id); kullanıcıya ait olmalı")] int evcilHayvanId,
            [Description("Veterinerin numarası (Id)")] int veterinerId,
            [Description("Hizmetin numarası (Id)")] int hizmetId,
            [Description("Başlangıç zamanı, yyyy-MM-ddTHH:mm biçiminde (ör. 2026-12-20T10:15). uygun_saatler aracındaki bir saat seçilmeli.")] DateTime baslangicZamani,
            [Description("İsteğe bağlı açıklama (en fazla 500 karakter)")] string? aciklama = null)
        {
            string kullaniciId = await KullaniciIdBul();

            // Başkasının hayvanına randevu alınamaz
            bool hayvanUygun = await _context.EvcilHayvanlar.AnyAsync(e => e.Id == evcilHayvanId && e.SahipId == kullaniciId);
            if (!hayvanUygun)
            {
                throw new McpException("Bu numarada size ait bir evcil hayvan yok.");
            }
            if (aciklama != null && aciklama.Length > 500)
            {
                throw new McpException("Açıklama en fazla 500 karakter olabilir.");
            }

            var randevu = new Randevu
            {
                EvcilHayvanId = evcilHayvanId,
                VeterinerId = veterinerId,
                HizmetId = hizmetId,
                BaslangicZamani = baslangicZamani,
                Aciklama = aciklama
            };

            // Çakışma, çalışma saati ve tarih kuralları serviste denetlenir
            var hata = await _randevuServisi.Kaydet(randevu);
            if (hata != null)
            {
                throw new McpException(hata);
            }

            return "Randevu alındı. Randevu no: " + randevu.Id + ", zaman: " +
                randevu.BaslangicZamani.ToString("dd.MM.yyyy HH:mm") + " - " + randevu.BitisZamani.ToString("HH:mm") +
                ", ücret: " + randevu.Ucret + " TL, durum: onay bekliyor.";
        }

        // İstekteki X-Api-Key başlığından kullanıcıyı bulur.
        // Anahtar yoksa ya da yanlışsa McpException fırlatır; mesajı istemciye hata olarak gider.
        private async Task<string> KullaniciIdBul()
        {
            string? anahtar = _httpContextAccessor.HttpContext?.Request.Headers[AnahtarIslemleri.BaslikAdi].ToString();
            if (string.IsNullOrEmpty(anahtar))
            {
                throw new McpException("Anahtar gönderilmedi. " + AnahtarIslemleri.BaslikAdi + " başlığı gerekli.");
            }

            // Veritabanında özet tutulduğu için gelen anahtarın da özeti aranır
            string ozet = AnahtarIslemleri.Ozetle(anahtar);
            var token = await _context.UserTokens.FirstOrDefaultAsync(t =>
                t.LoginProvider == AnahtarIslemleri.Saglayici &&
                t.Name == AnahtarIslemleri.TokenAdi &&
                t.Value == ozet);
            if (token == null)
            {
                throw new McpException("Geçersiz anahtar.");
            }
            return token.UserId;
        }
    }
}
