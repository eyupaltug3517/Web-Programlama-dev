using System.ComponentModel.DataAnnotations;

namespace VetTakip.Models
{
    // Cerrahi, dahiliye gibi veteriner uzmanlık alanları.
    public class Uzmanlik
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Uzmanlık adı zorunludur.")]
        [StringLength(80, ErrorMessage = "Uzmanlık adı en fazla 80 karakter olabilir.")]
        [Display(Name = "Uzmanlık Adı")]
        public string Ad { get; set; } = "";

        // Bu uzmanlığa sahip veterinerler (çoka çok)
        public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
    }
}
