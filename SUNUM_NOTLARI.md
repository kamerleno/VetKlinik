# Sunum Notları

## MCP ucunun yetkilendirilmesi

**Ne yapıldı?** `/mcp` adresine gelen her istekte geçerli bir Bearer token zorunlu. Token yoksa, hatalıysa veya süresi dolmuşsa istek araçlara ulaşmadan `401 Unauthorized` ile reddediliyor.

**Akış**

1. Kullanıcı siteye giriş yapar, `/Profil` sayfasında token oluşturur. Token bir kez gösterilir, veritabanında yalnızca SHA-256 özeti saklanır.
2. İstemci her istekte `Authorization: Bearer <token>` başlığını gönderir.
3. `McpBearerAuthMiddleware` özeti `ApiTokenlar` tablosunda arar ve son kullanma tarihini kontrol eder.
4. Token geçerliyse istek o kullanıcı adına araca ulaşır, değilse 401 döner.

**Neden middleware, neden `RequireAuthorization` değil?**

- Projenin varsayılan kimlik doğrulaması Identity çerezi. Tek başına `RequireAuthorization()` token'sız isteği 401 yerine giriş sayfasına yönlendirirdi (302) ve çerezle gelen isteği de kabul ederdi.
- Bunu düzeltmek için ayrıca özel bir `AuthenticationHandler` ve policy yazmak gerekirdi.
- Token doğrulama zaten middleware'deydi. Reddetme kararını da oraya koyunca kural tek yerde kaldı.

**Token süresi**

- `ApiToken.SonKullanmaTarihi` isteğe bağlıdır. Varsayılan 30 gün, `null` ise süresiz.
- `ApiTokenSonKullanmaTarihi` migration'ı sütunu ekler ve eski token'lara oluşturulma tarihinden itibaren 30 gün verir.

**İkinci koruma katmanı:** `asi_takvimi` ve `randevu_olustur` araçlarındaki `SahipId == UserId` kontrolleri duruyor. Geçerli token'ı olan kullanıcı da yalnızca kendi hayvanına erişir.

## Klinik çalışma saatleri

- Her gün için bir `KlinikSaati` kaydı var: açılış, kapanış ve kapalı bilgisi. Admin `/KlinikSaati` sayfasından düzenler, herkes görebilir.
- Uygun saat listesi, veterinerin saati ile kliniğin saatinin **kesişiminden** üretilir.
- Liste atlanıp doğrudan istek gönderilse bile `RandevuService` klinik saatini yeniden kontrol eder.

## Randevu düzenleme ve silme

- Kurallar tek yerde: `RandevuService.KurallariKontrolEt`. Oluşturma, düzenleme, REST API ve MCP aynı kontrolden geçer.
- Düzenlenen randevu kendisiyle çakışmış sayılmaz (`haricRandevuId`) ve yeniden "Bekliyor" durumuna döner, çünkü veteriner yeni saati onaylamadı.
- Üye yalnızca kendi randevusunu düzenler veya siler. Başkasının randevusunda 404 döner.
- Üye onaylanan randevuyu önce iptal etmelidir. Tamamlanan randevu hasta geçmişi olduğu için yalnızca Admin silebilir.
- Form doğrulaması hem istemcide (jQuery Validation) hem sunucuda (`RandevuFormViewModel`) yapılır.

## Ortak servis katmanı

- MCP araçları veritabanına doğrudan erişmez: `IHizmetService`, `IAsiService` ve `IRandevuService` kullanır.
- Randevu kuralları web sayfası, REST API ve MCP için aynı `RandevuService` içindedir.
- Muayene notu yalnızca "Tamamlandı" durumundaki randevuya girilebilir. Kontrol serviste yapılır.

## Canlı gösterim

```bash
# Token yok: 401
curl -i -X POST https://localhost:7118/mcp
```

Ardından `/Profil` sayfasından token oluşturup MCP Inspector ile bağlanın ve `hizmetleri_listele` aracını çağırın.

## Gelebilecek sorular

- **401 ile 403 farkı nedir?** 401: kimlik doğrulanamadı. 403: kimlik belli ama yetki yok.
- **Token neden özetlenerek saklanıyor?** Veritabanı sızsa bile özetten token geri elde edilemez.
- **Siteye giriş yapmış olmak `/mcp` için yeterli mi?** Hayır, çerez kabul edilmez, token gerekir.
