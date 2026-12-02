using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetTakip.Models;

namespace VetTakip.Data
{
    // Uygulama her açıldığında çalışır; eksik olan rolleri ve admin hesabını ekler.
    public static class TohumVeri
    {
        // Admin bilgileri ödevde verildiği için kodda duruyor.
        private const string AdminEposta = "Y265012027@sakarya.edu.tr";
        private const string AdminParola = "sau";

        public static async Task YukleAsync(IServiceProvider servisler)
        {
            var context = servisler.GetRequiredService<VetTakipDbContext>();
            var roleManager = servisler.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = servisler.GetRequiredService<UserManager<Kullanici>>();

            // Veritabanı yoksa oluşturur, bekleyen migration varsa uygular.
            await context.Database.MigrateAsync();

            string[] roller = { Roller.Admin, Roller.Veteriner, Roller.Sahip };
            foreach (var rol in roller)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                {
                    await roleManager.CreateAsync(new IdentityRole(rol));
                }
            }

            var admin = await userManager.FindByEmailAsync(AdminEposta);
            if (admin == null)
            {
                admin = new Kullanici
                {
                    UserName = AdminEposta,
                    Email = AdminEposta,
                    Ad = "Sistem",
                    Soyad = "Yöneticisi"
                };

                var sonuc = await userManager.CreateAsync(admin, AdminParola);
                if (!sonuc.Succeeded)
                {
                    var hatalar = string.Join(" ", sonuc.Errors.Select(h => h.Description));
                    throw new InvalidOperationException("Admin hesabı oluşturulamadı: " + hatalar);
                }
            }

            if (!await userManager.IsInRoleAsync(admin, Roller.Admin))
            {
                await userManager.AddToRoleAsync(admin, Roller.Admin);
            }
        }
    }
}
