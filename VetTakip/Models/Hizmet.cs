using System.ComponentModel.DataAnnotations;

namespace VetTakip.Models
{
    // Muayene, aşı, tıraş gibi klinikte verilen hizmetler.
    public class Hizmet
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hizmet adı zorunludur.")]
        [StringLength(100, ErrorMessage = "Hizmet adı en fazla 100 karakter olabilir.")]
        [Display(Name = "Hizmet Adı")]
        public string Ad { get; set; } = "";

        [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
        [Display(Name = "Açıklama")]
        public string? Aciklama { get; set; }

        [Required(ErrorMessage = "Süre zorunludur.")]
        [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
        [Display(Name = "Süre (dakika)")]
        public int SureDakika { get; set; }

        [Required(ErrorMessage = "Ücret zorunludur.")]
        [Range(0, 100000, ErrorMessage = "Ücret 0 ile 100000 arasında olmalıdır.")]
        [Display(Name = "Ücret (TL)")]
        public decimal Ucret { get; set; }

        [Required(ErrorMessage = "Klinik seçiniz.")]
        [Display(Name = "Klinik")]
        public int KlinikId { get; set; }
        public Klinik? Klinik { get; set; }

        // Bu hizmeti verebilen veterinerler (çoka çok)
        public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}
