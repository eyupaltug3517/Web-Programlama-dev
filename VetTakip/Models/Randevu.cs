using System.ComponentModel.DataAnnotations;

namespace VetTakip.Models
{
    public class Randevu
    {
        public int Id { get; set; }

        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }

        [Display(Name = "Veteriner")]
        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        [Display(Name = "Hizmet")]
        public int HizmetId { get; set; }
        public Hizmet? Hizmet { get; set; }

        [Display(Name = "Başlangıç")]
        public DateTime BaslangicZamani { get; set; }

        // Başlangıç + hizmet süresi. Çakışma kontrolünde kullanılacak.
        [Display(Name = "Bitiş")]
        public DateTime BitisZamani { get; set; }

        // Randevu alındığı andaki ücret. Hizmetin fiyatı sonradan değişse de bu değişmez.
        [Display(Name = "Ücret (TL)")]
        public decimal Ucret { get; set; }

        public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

        [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
        [Display(Name = "Açıklama")]
        public string? Aciklama { get; set; }

        // Muayeneden sonra veteriner yazar.
        [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
        [Display(Name = "Muayene Notu")]
        public string? MuayeneNotu { get; set; }

        [Display(Name = "Oluşturulma Tarihi")]
        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
    }
}
