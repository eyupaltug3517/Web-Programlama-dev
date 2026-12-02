using System.ComponentModel.DataAnnotations;

namespace VetTakip.Models
{
    // Kayıt formunun alanları
    public class KayitViewModel
    {
        [Required(ErrorMessage = "Ad zorunludur.")]
        [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
        public string Ad { get; set; } = "";

        [Required(ErrorMessage = "Soyad zorunludur.")]
        [StringLength(50, ErrorMessage = "Soyad en fazla 50 karakter olabilir.")]
        public string Soyad { get; set; } = "";

        [Required(ErrorMessage = "E-posta zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [StringLength(100, ErrorMessage = "E-posta en fazla 100 karakter olabilir.")]
        [Display(Name = "E-posta")]
        public string Eposta { get; set; } = "";

        [Required(ErrorMessage = "Parola zorunludur.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Parola en az 3, en fazla 100 karakter olmalıdır.")]
        [DataType(DataType.Password)]
        public string Parola { get; set; } = "";

        [Required(ErrorMessage = "Parola tekrarı zorunludur.")]
        [Compare(nameof(Parola), ErrorMessage = "Parolalar aynı değil.")]
        [DataType(DataType.Password)]
        [Display(Name = "Parola (tekrar)")]
        public string ParolaTekrar { get; set; } = "";
    }
}
