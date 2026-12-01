using System.ComponentModel.DataAnnotations;

namespace VetTakip.Models
{
    // Veritabanında sayı olarak tutulur (0, 1, 2...).
    public enum RandevuDurumu
    {
        [Display(Name = "Onay Bekliyor")]
        Bekliyor,

        [Display(Name = "Onaylandı")]
        Onaylandi,

        [Display(Name = "Reddedildi")]
        Reddedildi,

        [Display(Name = "İptal Edildi")]
        IptalEdildi,

        [Display(Name = "Tamamlandı")]
        Tamamlandi
    }
}
