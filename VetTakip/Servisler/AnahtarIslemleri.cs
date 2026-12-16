using System.Security.Cryptography;
using System.Text;

namespace VetTakip.Servisler
{
    // MCP anahtarı ile ilgili küçük yardımcılar.
    // Anahtar, Identity'nin hazır AspNetUserTokens tablosunda tutulur (yeni tablo/migration gerekmez).
    public static class AnahtarIslemleri
    {
        // AspNetUserTokens tablosundaki satırı tanıtan iki ad
        public const string Saglayici = "VetTakipMcp";
        public const string TokenAdi = "Anahtar";

        // İstemcinin anahtarı göndereceği HTTP başlığı
        public const string BaslikAdi = "X-Api-Key";

        // Tahmin edilemeyen 32 baytlık rastgele anahtar (64 karakterlik metin)
        public static string Uret()
        {
            return Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        }

        // Veritabanına anahtarın kendisi değil SHA256 özeti yazılır.
        // Veritabanı ele geçse bile anahtar okunamaz (parolalardaki mantık).
        public static string Ozetle(string anahtar)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar)));
        }
    }
}
