# VetKlinik — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| Alan | Bilgi |
|------|-------|
| **Öğrenci No** | `B241210093` |
| **Ad Soyad** | Esra Özlem Coşkun |
| **Ders Grubu** | `B` |
| **GitHub** | `https://github.com/kamerleno/VetKlinik` |

---

## 1. Proje Tanıtımı

VetKlinik; tek bir veteriner kliniğinin randevu, hasta ve aşı takibini yöneten bir web uygulamasıdır.

### Temel Özellikler

| Özellik | Açıklama |
|---------|----------|
| **Rol tabanlı yetkilendirme** | Admin / Veteriner / Üye — her rol farklı sayfalara erişebilir |
| **Randevu sistemi** | Hizmet ve tarih seçilince müsait veteriner ve saatler anlık yüklenir; çakışma kontrolü servis katmanında yapılır |
| **Aşı takibi** | Geçmiş aşılar listelenir; yaklaşan ve geçen dozlar renkli uyarılarla vurgulanır |
| **Fotoğraf yükleme** | Evcil hayvan profil fotoğrafı (JPEG/PNG/WebP, max 2 MB) |
| **REST API** | 5 JSON ucu; Swagger arayüzü ile tarayıcıdan test |
| **MCP Sunucusu** | Yapay zekâ asistanları (Claude, MCP Inspector) uygulamaya bağlanıp randevu oluşturabilir |
| **Admin Paneli** | Özet sayaçlar, bugünün randevuları, ciro raporu (API'den fetch) |

---

## 2. Kullanılan Teknolojiler

| Teknoloji | Sürüm / Notlar |
|-----------|----------------|
| **ASP.NET Core MVC** | .NET 11, C# |
| **Entity Framework Core** | 11.x — Code First, Migration |
| **ASP.NET Core Identity** | Rol tabanlı kimlik doğrulama, cookie tabanlı oturum |
| **SQL Server LocalDB** | `(localdb)\mssqllocaldb` — kurulum gerektirmez |
| **Bootstrap 5** | CDN, Bootstrap Icons v1.11.3 |
| **JavaScript / Fetch API** | Uygun saat slotları ve ciro raporunun dinamik yüklenmesi |
| **Swashbuckle / Swagger** | REST API dokümantasyonu ve test arayüzü |
| **ModelContextProtocol.AspNetCore** | MCP C# SDK — HTTP transport ile `/mcp` ucunda |

---

## 3. Kurulum ve Çalıştırma

### Gereksinimler

- [.NET 11 SDK](https://dotnet.microsoft.com/download)
- SQL Server LocalDB (Visual Studio ile birlikte gelir; yoksa *SQL Server Express LocalDB* kurun)

### Adımlar

```bash
# 1. Depoyu klonlayın
git clone https://github.com/kamerleno/VetKlinik.git
cd VetKlinik

# 2. Bağımlılıkları yükleyin
dotnet restore

# 3. Uygulamayı başlatın (veritabanı ve seed verisi otomatik oluşur)
dotnet run --project VetKlinik/VetKlinik.csproj
```

Tarayıcıda açın: **https://localhost:7118**

> Veritabanı ilk çalıştırmada `MigrateAsync()` ile otomatik oluşturulur ve `SeedData` ile örnek veriler eklenir. `dotnet ef database update` çalıştırmanıza gerek yoktur.

### Test Hesapları

| Rol | E-posta | Şifre |
|-----|---------|-------|
| **Admin** | `B241210093@sakarya.edu.tr` | `sau` |
| **Veteriner** | `drmehmet.yilmaz@sakarya.edu.tr` | `sau` |
| **Üye** | `ayse.kaya@gmail.com` | `sau` |

> Admin e-postasını değiştirmek için: `VetKlinik/Data/SeedData.cs` → 10. satır `AdminOgrenciNo` sabiti.

### Swagger (REST API test arayüzü)

Uygulama çalışırken: **https://localhost:7118/swagger**

---

## 4. Veritabanı Modeli

### ER Diyagramı

```mermaid
erDiagram
    ApplicationUser {
        string Id PK
        string AdSoyad
        string Email
    }
    Veteriner {
        int Id PK
        string AdSoyad
        string Unvan
        string Telefon
        string KullaniciId FK
    }
    UzmanlikAlani {
        int Id PK
        string Ad
    }
    Hizmet {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
    }
    MusaitlikSaati {
        int Id PK
        int Gun
        string Baslangic
        string Bitis
        int VeterinerId FK
    }
    EvcilHayvan {
        int Id PK
        string Ad
        string Tur
        string Irk
        string DogumTarihi
        decimal Kilo
        string FotografYolu
        string SahipId FK
    }
    AsiKaydi {
        int Id PK
        string AsiAdi
        string YapildigiTarih
        string SonrakiDozTarihi
        int EvcilHayvanId FK
    }
    Randevu {
        int Id PK
        datetime Baslangic
        int SureDakika
        decimal Ucret
        int Durum
        string MuayeneNotu
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
    }
    ApiToken {
        int Id PK
        string KullaniciId FK
        string TokenHash
        datetime OlusturmaTarihi
        datetime SonKullanmaTarihi
        string Etiket
    }
    KlinikSaati {
        int Id PK
        int Gun
        bool Kapali
        string Acilis
        string Kapanis
    }

    ApplicationUser ||--o{ EvcilHayvan : "sahip olur"
    ApplicationUser ||--o| Veteriner : "hesap bagli"
    ApplicationUser ||--o{ ApiToken : "sahiptir"
    EvcilHayvan ||--o{ AsiKaydi : "icerir"
    EvcilHayvan ||--o{ Randevu : "icin yapilir"
    Veteriner ||--o{ Randevu : "gerceklestirir"
    Veteriner }o--o{ UzmanlikAlani : "uzmanlasiyor"
    Veteriner }o--o{ Hizmet : "verebilir"
    Veteriner ||--o{ MusaitlikSaati : "sahiptir"
    Hizmet ||--o{ Randevu : "icin yapilir"
```

### Tablolar

| Tablo | Açıklama |
|-------|----------|
| `AspNetUsers` | Identity kullanıcı tablosu; `AdSoyad` alanı eklendi |
| `Veterinerler` | Klinik veterinerleri; Identity hesabına `KullaniciId` FK ile bağlı |
| `UzmanlikAlanlari` | Veterinerlerin uzmanlık alanları (N-N ilişki) |
| `Hizmetler` | Klinikte sunulan hizmetler; süre ve ücret bilgisi |
| `MusaitlikSaatleri` | Veteriner × gün bazlı çalışma saatleri |
| `KlinikSaatleri` | Kliniğin gün bazlı açılış ve kapanış saatleri; kapalı gün bilgisi |
| `EvcilHayvanlar` | Üyeye ait evcil hayvan kayıtları; fotoğraf yolu |
| `AsiKayitlari` | Aşı geçmişi; sonraki doz tarihi takibi |
| `Randevular` | Durum: Bekliyor / Onaylandi / Reddedildi / Tamamlandi / IptalEdildi |
| `ApiTokenlar` | MCP erişim tokenları; sadece SHA-256 hash'i saklar |

---

## 5. Roller ve Yetkiler

| İşlem | Admin | Veteriner | Üye |
|-------|:-----:|:---------:|:---:|
| Hizmet CRUD | ++ | — | Listeleme |
| Veteriner CRUD | + | — | — |
| Uzmanlık Alanı CRUD | + | — | — |
| Klinik saatlerini düzenleme | + | Görüntüleme | Görüntüleme |
| Tüm hayvanları görme | + | Yalnızca detay sayfası | Sadece kendisininkiler |
| Aşı ekleme / düzenleme | + | + | — |
| Tüm randevuları görme | + | Kendi randevuları | Kendi randevuları |
| Randevu onaylama / reddetme | + | + (kendi) | — |
| Randevu düzenleme (Bekliyor / Onaylandı) | + | — |  +(kendi) |
| Randevu silme | + | — | +(kendi; onaylanan ve tamamlananlar hariç) |
| Randevu iptali (Bekliyor / Onaylandı) | — | — | + (kendi) |
| Muayene notu girme (tamamlanan randevu) | + | + (kendi) | — |
| Admin paneli | + | — | — |
| Ciro raporu (API) | + | — | — |
| MCP araçları | + | + | + |

---

## 6. Randevu Çakışma Algoritması

Randevu oluşturulurken veya uygun saatler hesaplanırken **iki zaman aralığının çakışıp çakışmadığı** şu formülle belirlenir:

```
Yeni randevu:     [b1, e1)   →  b1 = başlangıç, e1 = b1 + süre
Mevcut randevu:   [b2, e2)

Çakışma koşulu:   b1 < e2  VE  b2 < e1
```

| Durum | b1 < e2 | b2 < e1 | Çakışır mı? |
|-------|:-------:|:-------:|:-----------:|
| Yeni bitmeden mevcut başlar | + | + | **Evet** |
| Yeni mevcut bittikten sonra başlar | hayır | + | **Hayır** |
| Yeni mevcut başlamadan biter | + | hayır | **Hayır** |

Kod olarak (`Services/RandevuService.cs`):

```csharp
bool cakismaVar = vetRandevular.Any(r => {
    var b2 = r.Baslangic;
    var e2 = r.Baslangic.AddMinutes(r.SureDakika);
    return anlikSlot < e2 && b2 < slotBit;
});
```

Kontrol yalnızca **Bekliyor** ve **Onaylandi** durumundaki randevulara karşı yapılır. İptal veya reddedilen randevular yeni randevu alınmasını engellemez.

---

## 7. Ekran Görüntüleri

### Ana Sayfa (Hizmet Kartları)

![Ana Sayfa](docs/images/anasayfa.png)

### Randevu Alma (Dinamik Saat Seçimi)

![Randevu Alma](docs/images/randevu_olustur.png)

### Evcil Hayvan Detayı (Aşı Takvimi)

![Hayvan Detay](docs/images/hayvan_detay.png)

### Admin Paneli (Özet + Ciro Raporu)

![Admin Paneli](docs/images/admin_panel.png)

### Swagger API Arayüzü

![Swagger](docs/images/swagger.png)

### MCP Inspector Bağlantısı

![MCP Inspector](docs/images/mcp_inspector.png)

---

## 8. REST API Uçları

| Method | Uç | Yetki | Açıklama |
|--------|----|-------|----------|
| `GET` | `/api/veterinerler` | Herkese açık | Tüm veterinerler (uzmanlıklarıyla) |
| `GET` | `/api/veterinerler/uygun?hizmetId=1&tarih=2026-12-20` | Herkese açık | Belirli tarihte müsait veteriner ve saatler |
| `GET` | `/api/evcilhayvanlar/{id}/asilar` | Sahip / Vet / Admin | Evcil hayvanın aşı geçmişi |
| `GET` | `/api/raporlar/hizmetler?baslangic=2026-01-01&bitis=2026-12-31` | Admin | Hizmet bazlı randevu sayısı ve ciro |
| `POST` | `/api/randevular` | Giriş gerekli | Yeni randevu oluştur |

Tüm uçları tarayıcıdan denemek için: **https://localhost:7118/swagger**

Alternatif olarak `VetKlinik.http` dosyasını Visual Studio / VS Code REST Client uzantısıyla kullanabilirsiniz.

### Örnek İstek ve Yanıt

**İstek — `POST /api/randevular`**

```http
POST https://localhost:7118/api/randevular
Content-Type: application/json
Cookie: .AspNetCore.Identity.Application=<cookie>

{
  "evcilHayvanId": 1,
  "veterinerId": 1,
  "hizmetId": 1,
  "baslangic": "2026-12-22T10:00:00"
}
```

**Başarılı yanıt — 201 Created**

```json
{
  "id": 5,
  "baslangic": "2026-12-22T10:00:00",
  "sureDakika": 30,
  "ucret": 500.00,
  "durum": "Bekliyor"
}
```

**Çakışma hatası — 400 Bad Request**

```json
{
  "hata": "Seçilen saat 10:00–10:30 arasındaki randevuyla çakışıyor."
}
```

---

**İstek — `GET /api/raporlar/hizmetler?baslangic=2026-01-01&bitis=2026-12-31`**

**Yanıt — 200 OK**

```json
[
  {
    "hizmetAdi": "Kısırlaştırma",
    "randevuSayisi": 4,
    "toplamCiro": 10000.00
  },
  {
    "hizmetAdi": "Genel Muayene",
    "randevuSayisi": 20,
    "toplamCiro": 10000.00
  },
  {
    "hizmetAdi": "Diş Temizliği",
    "randevuSayisi": 12,
    "toplamCiro": 9600.00
  }
]
```

---

## 9. MCP Araçları (Yapay Zekâ Entegrasyonu)

Uygulama, **Model Context Protocol (MCP)** desteğiyle yapay zekâ asistanlarının randevu sorgulayıp oluşturmasına olanak tanır.

**MCP ucu:** `https://localhost:7118/mcp`

### Araçlar

| Araç | Parametreler | Yetki | Açıklama |
|------|-------------|-------|----------|
| `hizmetleri_listele` | — | Token gerekli | Klinikte sunulan hizmetleri, sürelerini ve ücretlerini listeler |
| `uygun_saatler` | `hizmetId`, `tarih` | Token gerekli | Belirtilen tarihte belirtilen hizmet için müsait veteriner ve saatler |
| `asi_takvimi` | `hayvanAdi` | Token gerekli | Kullanıcının belirtilen adlı hayvanının aşı takvimi |
| `randevu_olustur` | `hayvanAdi`, `hizmetId`, `veterinerId`, `tarihSaat` | Token gerekli | Çakışma kontrolüyle randevu oluşturur; hata varsa nedenini açıklar |

### MCP Inspector ile Test (Adım Adım)

```bash
# 1. Uygulamayı başlatın
dotnet run --project VetKlinik/VetKlinik.csproj

# 2. Tarayıcıda https://localhost:7118 adresine gidin ve giriş yapın

# 3. Profil sayfasından erişim anahtarı oluşturun:
#    Navbar sağ üst → "API Anahtarı" → "Yeni Anahtar Oluştur"
#    Oluşan token'ı kopyalayın (yalnızca bir kez gösterilir!)

# 4. MCP Inspector'ı başlatın (Node.js gerekli)
npx @modelcontextprotocol/inspector
```

**Inspector bağlantı ayarları:**

| Alan | Değer |
|------|-------|
| Transport | `Streamable HTTP` |
| URL | `https://localhost:7118/mcp` |
| Custom Headers | `Authorization: Bearer <kopyaladığınız_token>` |

5. **"Connect"** butonuna basın → araçlar listesi görünür → istediğiniz aracı çağırın.

![MCP Inspector](docs/images/mcp_inspector.png)

### Token Güvenlik Modeli

Oluşturulan ham token **asla veritabanına yazılmaz** — yalnızca SHA-256 hash'i saklanır. Ham token yalnızca oluşturulduğu anda bir kez gösterilir. Benzer yaklaşım: GitHub Personal Access Tokens, npm auth tokens.

`/mcp` adresine gelen her istekte geçerli bir Bearer token zorunludur; token yoksa, hatalıysa veya süresi dolmuşsa istek araçlara ulaşmadan `401 Unauthorized` döner. Tokenlar varsayılan olarak 30 gün geçerlidir (`ApiToken.SonKullanmaTarihi`).

---

## 10. Proje Yapısı

```
VetKlinik/
├── Controllers/
│   ├── Api/                       # REST API kontrolörleri
│   ├── AdminController.cs         # Admin paneli
│   ├── EvcilHayvanController.cs
│   ├── RandevuController.cs
│   └── ...
├── Data/
│   ├── ApplicationDbContext.cs
│   ├── Migrations/
│   └── SeedData.cs                # Otomatik veri tohumu
├── Dtos/                          # API yanıt modelleri (DTO)
├── McpTools/
│   └── VetKlinikTools.cs          # 4 MCP aracı
├── Middleware/
│   └── McpBearerAuthMiddleware.cs # Bearer token doğrulama
├── Models/
│   ├── ViewModels/
│   └── ...
├── Services/
│   ├── IRandevuService.cs
│   ├── RandevuService.cs          # Çakışma algoritması burada
│   ├── IHizmetService.cs
│   ├── HizmetService.cs
│   ├── IAsiService.cs
│   └── AsiService.cs
├── Views/
│   └── ...
├── wwwroot/
│   ├── css/site.css               # CSS değişkenleri ile tema
│   └── uploads/                   # Yüklenen hayvan fotoğrafları
├── Program.cs                     # DI, middleware, MCP kayıtları
└── VetKlinik.http                 # REST Client test dosyası
```

---

## 11. Teslim Kontrol Listesi

- [x] `dotnet build` 0 hata; uygulama açılıyor; veritabanı otomatik oluşuyor
- [x] Admin `B241210093@sakarya.edu.tr` / `sau` ile giriş yapılabiliyor
- [x] Üye adres çubuğunda id değiştirerek başka üyenin kaydına erişemiyor
- [x] REST API uçları Swagger'dan test edildi
- [x] MCP Inspector bağlantısı kuruldu, araçlar çağrıldı
- [ ] Ekran görüntüleri `docs/images/` klasörüne eklendi
- [ ] Öğrenci numarası ve GitHub linki README'de güncellendi
- [ ] Depo **public** (gizli pencerede kontrol edildi)
- [ ] `bin/`, `obj/`, `.vs/` depoda yok (`.gitignore`)
- [ ] SABİS'e 3 satırlık `.txt` yüklendi (öğrenci no / ad soyad / GitHub adresi)
- [ ] 23:59'dan sonra push yapılmadı
