using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetTakip.Models;

namespace VetTakip.Controllers
{
    // Kayıt, giriş ve çıkış işlemleri
    public class HesapController : Controller
    {
        private readonly UserManager<Kullanici> _userManager;
        private readonly SignInManager<Kullanici> _signInManager;

        public HesapController(UserManager<Kullanici> userManager, SignInManager<Kullanici> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        public IActionResult Kayit()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Kayit(KayitViewModel model)
        {
            if (ModelState.IsValid)
            {
                var kullanici = new Kullanici
                {
                    UserName = model.Eposta,
                    Email = model.Eposta,
                    Ad = model.Ad,
                    Soyad = model.Soyad
                };

                // Parola veritabanına düz metin olarak değil, özetlenmiş (hash) olarak yazılır.
                var sonuc = await _userManager.CreateAsync(kullanici, model.Parola);
                if (sonuc.Succeeded)
                {
                    // Kendi kayıt olan herkes "Sahip" rolünü alır. Rol formdan seçilmez.
                    await _userManager.AddToRoleAsync(kullanici, Roller.Sahip);
                    await _signInManager.SignInAsync(kullanici, isPersistent: false);

                    TempData["msj"] = "Kaydınız oluşturuldu, hoş geldiniz.";
                    return RedirectToAction("Index", "Home");
                }

                foreach (var hata in sonuc.Errors.Select(h => h.Description).Distinct())
                {
                    ModelState.AddModelError("", hata);
                }
            }

            return View(model);
        }

        // returnUrl: giriş istenmeden önce gidilmek istenen sayfa
        public IActionResult Giris(string? returnUrl)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Giris(GirisViewModel model, string? returnUrl)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (ModelState.IsValid)
            {
                var sonuc = await _signInManager.PasswordSignInAsync(
                    model.Eposta, model.Parola, model.BeniHatirla, lockoutOnFailure: true);

                if (sonuc.Succeeded)
                {
                    TempData["msj"] = "Giriş yapıldı.";

                    // Yalnız kendi sitemizdeki adrese yönlendir (open redirect önlemi)
                    if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    {
                        return LocalRedirect(returnUrl);
                    }
                    return RedirectToAction("Index", "Home");
                }

                if (sonuc.IsLockedOut)
                {
                    ModelState.AddModelError("", "Çok fazla hatalı deneme. Hesap birkaç dakika kilitlendi.");
                }
                else
                {
                    ModelState.AddModelError("", "E-posta veya parola hatalı.");
                }
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cikis()
        {
            await _signInManager.SignOutAsync();
            TempData["msj"] = "Çıkış yapıldı.";
            return RedirectToAction("Index", "Home");
        }

        // Giriş yapmış ama rolü yetmeyen kullanıcı buraya gelir.
        public IActionResult ErisimEngellendi()
        {
            return View();
        }
    }
}
