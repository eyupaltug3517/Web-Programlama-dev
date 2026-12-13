using System.ComponentModel.DataAnnotations;

namespace VetTakip.Models
{
    // Veterinerin muayene notu formu
    public class MuayeneNotuViewModel
    {
        public int Id { get; set; } // randevunun Id'si

        [Required(ErrorMessage = "Muayene notu zorunludur.")]
        [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
        [Display(Name = "Muayene Notu")]
        public string MuayeneNotu { get; set; } = "";
    }
}
