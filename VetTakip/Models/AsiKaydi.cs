using System.ComponentModel.DataAnnotations;

namespace VetTakip.Models
{
    public class AsiKaydi
    {
        public int Id { get; set; }

        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
        [Display(Name = "Aşı Adı")]
        public string AsiAdi { get; set; } = "";

        [Required(ErrorMessage = "Uygulama tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Uygulama Tarihi")]
        public DateOnly UygulamaTarihi { get; set; }

        // Aşının tekrar edilmesi gerekiyorsa doldurulur.
        [DataType(DataType.Date)]
        [Display(Name = "Sonraki Aşı Tarihi")]
        public DateOnly? SonrakiTarih { get; set; }

        [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
        [Display(Name = "Not")]
        public string? Aciklama { get; set; }
    }
}
