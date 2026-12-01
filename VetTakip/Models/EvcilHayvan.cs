using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VetTakip.Models
{
    public class EvcilHayvan
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ad zorunludur.")]
        [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
        public string Ad { get; set; } = "";

        [Required(ErrorMessage = "Tür zorunludur.")]
        [StringLength(30, ErrorMessage = "Tür en fazla 30 karakter olabilir.")]
        [Display(Name = "Tür")]
        public string Tur { get; set; } = "";

        [StringLength(50, ErrorMessage = "Cins en fazla 50 karakter olabilir.")]
        public string? Cins { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Doğum Tarihi")]
        public DateOnly? DogumTarihi { get; set; }

        [Range(0.01, 1000, ErrorMessage = "Kilo 0,01 ile 1000 arasında olmalıdır.")]
        [Display(Name = "Kilo (kg)")]
        public decimal? Kilo { get; set; }

        // Fotoğrafın wwwroot altındaki yolu
        [Display(Name = "Fotoğraf")]
        public string? FotografYolu { get; set; }

        // Sahip formdan alınmaz, giriş yapan kullanıcıdan atanır.
        [ValidateNever]
        public string SahipId { get; set; } = "";
        public Kullanici? Sahip { get; set; }

        public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}
