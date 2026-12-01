using System.ComponentModel.DataAnnotations;

namespace VetTakip.Models
{
    public class Veteriner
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

        // Sadece get olduğu için veritabanında sütun oluşmaz.
        [Display(Name = "Veteriner")]
        public string AdSoyad
        {
            get { return Ad + " " + Soyad; }
        }

        [Display(Name = "Klinik")]
        public int KlinikId { get; set; }
        public Klinik? Klinik { get; set; }

        // Veterinerin sisteme giriş yaptığı hesap (isteğe bağlı)
        public string? KullaniciId { get; set; }
        public Kullanici? Kullanici { get; set; }

        public ICollection<Uzmanlik> Uzmanliklar { get; set; } = new List<Uzmanlik>();
        public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
        public ICollection<Musaitlik> Musaitlikler { get; set; } = new List<Musaitlik>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}
