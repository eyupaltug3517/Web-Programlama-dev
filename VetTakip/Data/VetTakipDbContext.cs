using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetTakip.Models;

namespace VetTakip.Data
{
    // IdentityDbContext sayesinde kullanıcı ve rol tabloları da bu veritabanında oluşur.
    public class VetTakipDbContext : IdentityDbContext<Kullanici>
    {
        public VetTakipDbContext(DbContextOptions<VetTakipDbContext> options) : base(options)
        {
        }

        public DbSet<Klinik> Klinikler { get; set; }
        public DbSet<Hizmet> Hizmetler { get; set; }
        public DbSet<Uzmanlik> Uzmanliklar { get; set; }
        public DbSet<Veteriner> Veterinerler { get; set; }
        public DbSet<Musaitlik> Musaitlikler { get; set; }
        public DbSet<EvcilHayvan> EvcilHayvanlar { get; set; }
        public DbSet<AsiKaydi> AsiKayitlari { get; set; }
        public DbSet<Randevu> Randevular { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            // Identity tablolarının ayarları için gerekli
            base.OnModelCreating(builder);

            // Restrict: bağlı kayıt varken silmeye izin verilmez.
            builder.Entity<Hizmet>()
                .HasOne(h => h.Klinik)
                .WithMany(k => k.Hizmetler)
                .HasForeignKey(h => h.KlinikId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Veteriner>()
                .HasOne(v => v.Klinik)
                .WithMany(k => k.Veterinerler)
                .HasForeignKey(v => v.KlinikId)
                .OnDelete(DeleteBehavior.Restrict);

            // Bir kullanıcı hesabı en fazla bir veterinere bağlanabilir.
            // Hesap silinirse veteriner kaydı kalır, KullaniciId boşalır.
            builder.Entity<Veteriner>()
                .HasOne(v => v.Kullanici)
                .WithOne()
                .HasForeignKey<Veteriner>(v => v.KullaniciId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<EvcilHayvan>()
                .HasOne(e => e.Sahip)
                .WithMany(k => k.EvcilHayvanlar)
                .HasForeignKey(e => e.SahipId)
                .OnDelete(DeleteBehavior.Restrict);

            // Cascade: veteriner silinince müsaitlik saatleri de silinir.
            builder.Entity<Musaitlik>()
                .HasOne(m => m.Veteriner)
                .WithMany(v => v.Musaitlikler)
                .HasForeignKey(m => m.VeterinerId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<AsiKaydi>()
                .HasOne(a => a.EvcilHayvan)
                .WithMany(e => e.AsiKayitlari)
                .HasForeignKey(a => a.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Cascade);

            // Randevu geçmişi kaybolmasın diye üç ilişki de Restrict
            builder.Entity<Randevu>()
                .HasOne(r => r.EvcilHayvan)
                .WithMany(e => e.Randevular)
                .HasForeignKey(r => r.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Randevu>()
                .HasOne(r => r.Veteriner)
                .WithMany(v => v.Randevular)
                .HasForeignKey(r => r.VeterinerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Randevu>()
                .HasOne(r => r.Hizmet)
                .WithMany(h => h.Randevular)
                .HasForeignKey(r => r.HizmetId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
