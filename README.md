# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** Y265012027
- **Ad Soyad:** Eyüp Altuğ Tunç
- **Ders Grubu:** 1. Öğretim B
- **GitHub:** https://github.com/eyupaltug3517/Web-Programlama-dev

Web Programlama dersi proje ödevi. Kliniğin hizmetleri, veteriner hekimler, evcil hayvanlar, aşı kayıtları ve randevular yönetilir. Ayrıca REST API ve MCP sunucusu vardır.

## Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10), C#
- Entity Framework Core (Code First, Migration), LINQ, SQLite
- ASP.NET Core Identity (üyelik ve roller)
- Bootstrap 5, jQuery
- ModelContextProtocol.AspNetCore (MCP sunucusu)

## Çalıştırma

.NET 10 SDK gerekir. Depo klasöründe:

```
dotnet run --project VetTakip
```

Adres: http://localhost:5184

İlk açılışta veritabanı (`vettakip.db`), roller ve admin hesabı kendiliğinden oluşur.

| Rol | E-posta | Parola |
|---|---|---|
| Admin | Y265012027@sakarya.edu.tr | sau |

Başka hazır veri yoktur. Randevu alabilmek için sırasıyla:

1. Admin klinik, hizmet, uzmanlık ve veteriner ekler, veterinerin müsaitlik saatlerini girer.
2. Hayvan sahibi siteye kayıt olur ve evcil hayvanını ekler.
3. Veterinerin de giriş yapabilmesi için siteye kayıt olması ve adminin bu hesabı veteriner kaydına bağlaması gerekir.

## Roller

| Rol | Yapabildikleri |
|---|---|
| Admin | Admin paneli, klinik, hizmet, uzmanlık, veteriner ve müsaitlik yönetimi, bütün hayvanlar ve randevular, ciro raporu |
| Veteriner | Kendisine alınan randevuları görür, onaylar veya reddeder, muayene notu yazar |
| Sahip | Kendi hayvanlarını ve aşı kayıtlarını yönetir, randevu alır, düzenler, iptal eder |

Kayıt olan herkes Sahip rolünü alır. Bir sahip, adres çubuğunda id değiştirse bile başkasının hayvanını veya randevusunu açamaz (404 döner).

## Ekran Görüntüleri

**Ana sayfa**

![Ana sayfa](docs/ekran/01-ana-sayfa.png)

**Kayıt sayfası (istemci tarafı doğrulama)**

![Kayıt sayfası (istemci tarafı doğrulama)](docs/ekran/02-kayit-dogrulama.png)

**Admin paneli**

![Admin paneli](docs/ekran/03-admin-paneli.png)

**Hizmetler (Admin)**

![Hizmetler (Admin)](docs/ekran/04-hizmetler.png)

**Veteriner ve müsaitlik saatleri (Admin)**

![Veteriner ve müsaitlik saatleri (Admin)](docs/ekran/05-veteriner-musaitlik.png)

**Evcil hayvan ve aşı kayıtları (Üye)**

![Evcil hayvan ve aşı kayıtları (Üye)](docs/ekran/06-evcil-hayvan-asilar.png)

**Randevu alma, uygun saatler (Üye)**

![Randevu alma, uygun saatler (Üye)](docs/ekran/07-randevu-al.png)

**Çakışma uyarısı**

![Çakışma uyarısı](docs/ekran/08-cakisma-uyarisi.png)

**Randevu onaylama / reddetme (Veteriner)**

![Randevu onaylama / reddetme (Veteriner)](docs/ekran/09-veteriner-onay.png)

**Muayene notu (Veteriner)**

![Muayene notu (Veteriner)](docs/ekran/10-muayene-notu.png)

**Hizmet ciro raporu, REST API + jQuery (Admin)**

![Hizmet ciro raporu, REST API + jQuery (Admin)](docs/ekran/11-ciro-raporu.png)

## Veritabanı (ER Diyagramı)

```mermaid
erDiagram
    Kullanici ||--o{ EvcilHayvan : "sahibi"
    Kullanici |o--o| Veteriner : "hesabı"
    Klinik ||--o{ Hizmet : "verir"
    Klinik ||--o{ Veteriner : "çalıştırır"
    Veteriner }o--o{ Hizmet : "verebildiği"
    Veteriner }o--o{ Uzmanlik : "uzmanlığı"
    Veteriner ||--o{ Musaitlik : "çalışma saati"
    EvcilHayvan ||--o{ AsiKaydi : "aşıları"
    EvcilHayvan ||--o{ Randevu : "randevuları"
    Veteriner ||--o{ Randevu : "randevuları"
    Hizmet ||--o{ Randevu : "randevuları"

    Kullanici {
        string Id PK
        string Ad
        string Soyad
        string Email
    }
    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
        TimeOnly AcilisSaati
        TimeOnly KapanisSaati
    }
    Hizmet {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
        int KlinikId FK
    }
    Uzmanlik {
        int Id PK
        string Ad
    }
    Veteriner {
        int Id PK
        string Ad
        string Soyad
        string Telefon
        int KlinikId FK
        string KullaniciId FK
    }
    Musaitlik {
        int Id PK
        int VeterinerId FK
        DayOfWeek Gun
        TimeOnly BaslangicSaati
        TimeOnly BitisSaati
    }
    EvcilHayvan {
        int Id PK
        string Ad
        string Tur
        string Cins
        DateOnly DogumTarihi
        decimal Kilo
        string FotografYolu
        string SahipId FK
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        DateOnly UygulamaTarihi
        DateOnly SonrakiTarih
        string Aciklama
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        DateTime BaslangicZamani
        DateTime BitisZamani
        decimal Ucret
        RandevuDurumu Durum
        string Aciklama
        string MuayeneNotu
        DateTime OlusturmaTarihi
    }
```

- `Kullanici`, Identity'nin `AspNetUsers` tablosudur. Diyagramda yalnız kullanılan alanları gösterildi.
- Veteriner-Hizmet ve Veteriner-Uzmanlık ilişkileri çoka çoktur, ara tablolarını EF Core oluşturur.
- Ücret randevuya kopyalanır. Hizmetin fiyatı sonradan değişirse alınmış randevular etkilenmez.

## Randevu Kuralları

Kurallar `Servisler/RandevuServisi.cs` içindedir. Sayfalar, REST API ve MCP araçları aynı servisi kullanır. Aşı kayıtları da aynı şekilde `Servisler/AsiServisi.cs` üzerinden okunur.

1. Veteriner seçilen hizmeti vermelidir.
2. Randevu ileri bir zamanda ve en fazla 90 gün sonrasında olmalıdır.
3. Hizmetin süresi veterinerin çalışma saatine sığmalıdır.
4. Aynı saatte veterinerin ya da hayvanın başka randevusu olmamalıdır (süre dahil).

Durumlar:

- Onay Bekliyor → Onaylandı → Tamamlandı (muayene notu yazılınca)
- Onay Bekliyor → Reddedildi
- Onay Bekliyor veya Onaylandı → İptal Edildi

## REST API

| Metot | Adres | Yetki | Açıklama |
|---|---|---|---|
| GET | /api/veterinerler | herkes | Veterinerler (`klinikId`, `hizmetId`, `uzmanlikId` ile süzülür) |
| GET | /api/veterinerler/{id} | herkes | Tek veteriner |
| GET | /api/veterinerler/{id}/uygunsaatler?hizmetId=&tarih= | herkes | Boş saatler |
| GET | /api/randevular | giriş | Kullanıcının görebildiği randevular (`durum`, `baslangic`, `bitis` ile süzülür) |
| GET | /api/randevular/{id} | giriş | Tek randevu |
| POST | /api/randevular | Sahip, Admin | Randevu alır |
| GET | /api/raporlar/hizmetciro | Admin | Hizmete göre randevu sayısı ve ciro (`baslangic`, `bitis` ile süzülür) |

Durum kodları: 200 başarılı, 201 oluşturuldu, 400 hatalı istek, 401 giriş yok, 403 yetki yok, 404 bulunamadı.

Ciro Raporu sayfası, rapor API'sini jQuery ile çağırır (`wwwroot/js/rapor.js`).

**Örnek 1: boş saatler**

```
GET /api/veterinerler/1/uygunsaatler?hizmetId=1&tarih=2026-12-21
```

```json
["09:00", "09:15", "09:30", "09:45", "10:00", "10:15", "10:30", "10:45", "11:00", "11:15", "11:30"]
```

**Örnek 2: randevu alma**

```
POST /api/randevular
Content-Type: application/json

{
  "evcilHayvanId": 1,
  "veterinerId": 1,
  "hizmetId": 1,
  "baslangicZamani": "2026-12-21T10:00:00",
  "aciklama": "Kontrol"
}
```

Cevap: `201 Created`

```json
{
  "id": 1,
  "baslangicZamani": "2026-12-21T10:00:00",
  "bitisZamani": "2026-12-21T10:30:00",
  "durum": "Bekliyor",
  "hayvanAdi": "Pamuk",
  "hizmetAdi": "Genel Muayene",
  "veterinerAdi": "Ayşe Kaya",
  "ucret": 500.0
}
```

Aynı veterinere 10:15 için istek atılırsa cevap `400 Bad Request` olur: `Veterinerin bu saatte başka bir randevusu var.`

## MCP Sunucusu

Yapay zekâ asistanları (ör. Claude) `/mcp` adresinden bağlanıp şu araçları kullanabilir:

| Araç | Parametreler | Açıklama |
|---|---|---|
| `uygun_saatler` | veterinerId, hizmetId, tarih | Veterinerin o günkü boş saatlerini listeler |
| `asi_takvimi` | yok | Kullanıcının hayvanlarının aşılarını ve sonraki tarihlerini listeler |
| `randevu_olustur` | evcilHayvanId, veterinerId, hizmetId, baslangicZamani, aciklama | Kullanıcının kendi hayvanına randevu alır |

**Yetki:** Kullanıcı giriş yapıp "MCP Anahtarım" sayfasından anahtar oluşturur. Asistan bu anahtarı her istekte `X-Api-Key` başlığıyla gönderir. Veritabanında anahtarın kendisi değil SHA256 özeti durur. Araçlar yalnız anahtar sahibinin verisine erişir.

Claude Code'a ekleme:

```
claude mcp add --transport http vettakip http://localhost:5184/mcp --header "X-Api-Key: ANAHTARINIZ"
```

Örnek cevaplar:

```
asi_takvimi
Pamuk (hayvan no: 1) - Karma Aşı, yapıldı: 01.12.2026, sonraki: 01.12.2027

randevu_olustur
Randevu alındı. Randevu no: 3, zaman: 21.12.2026 11:00 - 11:30, ücret: 500.0 TL, durum: onay bekliyor.
```

Araçların bir MCP istemcisinden (MCP Inspector) çağrılması:

**asi_takvimi**

![asi_takvimi](docs/ekran/12-mcp-asi-takvimi.png)

**uygun_saatler**

![uygun_saatler](docs/ekran/13-mcp-uygun-saatler.png)

**randevu_olustur**

![randevu_olustur](docs/ekran/14-mcp-randevu-olustur.png)

## Klasör Yapısı

| Klasör | İçerik |
|---|---|
| Controllers | Sayfa ve API controller'ları |
| Models | Veritabanı sınıfları, form modelleri, DTO'lar |
| Views | Razor sayfaları |
| Data | DbContext, başlangıç verisi, Türkçe Identity mesajları |
| Servisler | Randevu kuralları, aşı sorguları, MCP araçları, anahtar işlemleri |
| Migrations | Veritabanı migration dosyaları |
