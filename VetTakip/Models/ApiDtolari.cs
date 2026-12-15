using System.ComponentModel.DataAnnotations;

namespace VetTakip.Models
{
    // DTO (Data Transfer Object): API'nin dışarıya gönderdiği ya da dışarıdan aldığı sade sınıflar.
    // Veritabanı sınıfları doğrudan gönderilmez; yoksa sahip bilgisi gibi gizli alanlar da giderdi
    // ve ilişkili nesneler birbirini gösterdiği için JSON sonsuz döngüye girerdi.

    public class VeterinerDto
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = "";
        public string? Telefon { get; set; }
        public string KlinikAdi { get; set; } = "";
        public List<string> Uzmanliklar { get; set; } = new List<string>();
        public List<string> Hizmetler { get; set; } = new List<string>();
    }

    public class RandevuDto
    {
        public int Id { get; set; }
        public DateTime BaslangicZamani { get; set; }
        public DateTime BitisZamani { get; set; }
        public string Durum { get; set; } = "";
        public string HayvanAdi { get; set; } = "";
        public string HizmetAdi { get; set; } = "";
        public string VeterinerAdi { get; set; } = "";
        public decimal Ucret { get; set; }
    }

    // API ile randevu alırken gönderilen bilgiler.
    // Ücret, bitiş ve durum burada yok; onları sunucu belirler.
    public class RandevuOlusturDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Evcil hayvan seçiniz.")]
        public int EvcilHayvanId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Veteriner seçiniz.")]
        public int VeterinerId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçiniz.")]
        public int HizmetId { get; set; }

        [Required(ErrorMessage = "Başlangıç zamanı zorunludur.")]
        public DateTime? BaslangicZamani { get; set; }

        [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
        public string? Aciklama { get; set; }
    }

    // Hizmet-ciro raporunun bir satırı
    public class HizmetCiroDto
    {
        public string HizmetAdi { get; set; } = "";
        public string KlinikAdi { get; set; } = "";
        public int RandevuSayisi { get; set; }
        public decimal ToplamCiro { get; set; }
    }
}
