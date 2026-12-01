using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetTakip.Models
{
    // Identity kullanıcısı. E-posta, parola vb. alanlar IdentityUser'dan gelir.
    public class Kullanici : IdentityUser
    {
        [Required(ErrorMessage = "Ad zorunludur.")]
        [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
        public string Ad { get; set; } = "";

        [Required(ErrorMessage = "Soyad zorunludur.")]
        [StringLength(50, ErrorMessage = "Soyad en fazla 50 karakter olabilir.")]
        public string Soyad { get; set; } = "";

        public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();
    }
}
