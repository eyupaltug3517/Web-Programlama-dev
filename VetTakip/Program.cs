using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetTakip.Data;
using VetTakip.Models;
using VetTakip.Servisler;

var builder = WebApplication.CreateBuilder(args);

// Türkçe kültür, ama ondalık ayırıcı nokta (150.50).
// jQuery doğrulaması da noktayı beklediği için tarayıcı ve sunucu aynı biçimi kullanır.
var kultur = new CultureInfo("tr-TR");
kultur.NumberFormat.NumberDecimalSeparator = ".";
kultur.NumberFormat.NumberGroupSeparator = ",";
kultur.NumberFormat.CurrencyDecimalSeparator = ".";
kultur.NumberFormat.CurrencyGroupSeparator = ",";
CultureInfo.DefaultThreadCurrentCulture = kultur;
CultureInfo.DefaultThreadCurrentUICulture = kultur;

// Add services to the container.
builder.Services.AddControllersWithViews(options =>
{
    // Model bağlama hata mesajları Türkçe olsun (ör. sayı alanına harf yazılırsa)
    options.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(deger => "Bu alan zorunludur.");
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((deger, alan) => "'" + deger + "' değeri " + alan + " için geçersiz.");
    options.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(alan => alan + " bir sayı olmalıdır.");
    // Adres satırından gelen yanlış değerler için (ör. /api/randevular?durum=xyz)
    options.ModelBindingMessageProvider.SetNonPropertyAttemptedValueIsInvalidAccessor(deger => "'" + deger + "' değeri geçersiz.");
});

// Veritabanı bağlantısı (SQLite). Bağlantı cümlesi appsettings.json içinde.
builder.Services.AddDbContext<VetTakipDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("VetTakip")));

// Identity: kullanıcı ve rol yönetimi
builder.Services.AddIdentity<Kullanici, IdentityRole>(options =>
{
    // Ödevde istenen admin parolası "sau" olduğu için parola kuralları gevşetildi.
    options.Password.RequiredLength = 3;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredUniqueChars = 1;

    options.User.RequireUniqueEmail = true;
})
    .AddEntityFrameworkStores<VetTakipDbContext>()
    .AddErrorDescriber<TurkceIdentityHatalari>()
    .AddDefaultTokenProviders();

// Giriş çerezi: yetkisiz isteklerde yönlendirilecek sayfalar
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";
});

// Randevu kuralları. AddScoped: her istek için bir nesne (DbContext ile aynı ömür)
builder.Services.AddScoped<RandevuServisi>();
builder.Services.AddScoped<AsiServisi>();

// MCP araçları istekteki X-Api-Key başlığını okuyabilsin diye
builder.Services.AddHttpContextAccessor();

// MCP sunucusu: yapay zekâ istemcileri /mcp adresinden McpAraclari'ndaki araçları çağırır.
// Stateless: her istek bağımsızdır, her çağrıda anahtar yeniden denetlenir.
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true)
    .WithTools<McpAraclari>();

var app = builder.Build();

// Roller ve admin hesabı (tohum veri)
using (var scope = app.Services.CreateScope())
{
    await TohumVeri.YukleAsync(scope.ServiceProvider);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

// MapStaticAssets yalnız derleme anında var olan dosyaları sunar.
// Çalışırken yüklenen hayvan fotoğrafları (wwwroot/uploads) için UseStaticFiles gerekir.
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication(); // kim olduğunu belirler
app.UseAuthorization();  // yetkisi var mı bakar

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// MCP sunucusunun adresi: http://localhost:5184/mcp (https profilinde https://localhost:7176/mcp)
app.MapMcp("/mcp");

app.Run();
