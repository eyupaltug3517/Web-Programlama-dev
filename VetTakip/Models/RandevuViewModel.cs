using System.ComponentModel.DataAnnotations;

namespace VetTakip.Models
{
    // Randevu alma/düzenleme formu. Ücret, bitiş zamanı ve durum formdan alınmaz.
    public class RandevuViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Evcil hayvan seçiniz.")]
        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }

        [Required(ErrorMessage = "Hizmet seçiniz.")]
        [Display(Name = "Hizmet")]
        public int HizmetId { get; set; }

        [Required(ErrorMessage = "Veteriner seçiniz.")]
        [Display(Name = "Veteriner")]
        public int VeterinerId { get; set; }

        [Required(ErrorMessage = "Tarih zorunludur.")]
        [DataType(DataType.Date)]
        public DateOnly? Tarih { get; set; }

        [Required(ErrorMessage = "Saat seçiniz.")]
        public TimeOnly? Saat { get; set; }

        [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
        [Display(Name = "Açıklama")]
        public string? Aciklama { get; set; }
    }
}
