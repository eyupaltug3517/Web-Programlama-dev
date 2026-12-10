using System.ComponentModel.DataAnnotations;

namespace VetTakip.Models
{
    // Veteriner ekleme/düzenleme formu. İşaretlenen uzmanlık ve hizmetlerin
    // yalnız Id'leri formdan gelir.
    public class VeterinerViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ad zorunludur.")]
        [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
        public string Ad { get; set; } = "";

        [Required(ErrorMessage = "Soyad zorunludur.")]
        [StringLength(50, ErrorMessage = "Soyad en fazla 50 karakter olabilir.")]
        public string Soyad { get; set; } = "";

        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [StringLength(20, ErrorMessage = "Telefon en fazla 20 karakter olabilir.")]
        public string? Telefon { get; set; }

        [Required(ErrorMessage = "Klinik seçiniz.")]
        [Display(Name = "Klinik")]
        public int KlinikId { get; set; }

        [Display(Name = "Kullanıcı Hesabı")]
        public string? KullaniciId { get; set; }

        public List<int> UzmanlikIdler { get; set; } = new List<int>();
        public List<int> HizmetIdler { get; set; } = new List<int>();
    }
}
