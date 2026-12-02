using Microsoft.AspNetCore.Identity;

namespace VetTakip.Data
{
    // Identity'nin İngilizce hata mesajlarından karşılaşabileceklerimizi Türkçeleştirir.
    public class TurkceIdentityHatalari : IdentityErrorDescriber
    {
        // Kullanıcı adı olarak e-posta kullanıldığı için iki mesaj aynı.
        public override IdentityError DuplicateUserName(string userName)
        {
            return new IdentityError
            {
                Code = nameof(DuplicateUserName),
                Description = "Bu e-posta adresi zaten kayıtlı."
            };
        }

        public override IdentityError DuplicateEmail(string email)
        {
            return new IdentityError
            {
                Code = nameof(DuplicateEmail),
                Description = "Bu e-posta adresi zaten kayıtlı."
            };
        }

        public override IdentityError InvalidUserName(string? userName)
        {
            return new IdentityError
            {
                Code = nameof(InvalidUserName),
                Description = "E-posta adresinde geçersiz karakter var (Türkçe harf kullanmayınız)."
            };
        }

        public override IdentityError PasswordTooShort(int length)
        {
            return new IdentityError
            {
                Code = nameof(PasswordTooShort),
                Description = $"Parola en az {length} karakter olmalıdır."
            };
        }
    }
}
