namespace VetTakip.Models
{
    // Rol adları tek yerde dursun diye sabit olarak tanımlandı.
    // Kullanımı: [Authorize(Roles = Roller.Admin)]
    public static class Roller
    {
        public const string Admin = "Admin";
        public const string Veteriner = "Veteriner";
        public const string Sahip = "Sahip"; // evcil hayvan sahibi
    }
}
