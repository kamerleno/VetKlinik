using System.ComponentModel;
using System.Text;
using ModelContextProtocol.Server;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.McpTools
{
    [McpServerToolType]
    public class VetKlinikTools(
        IRandevuService randevuService,
        IHizmetService hizmetService,
        IAsiService asiService,
        IHttpContextAccessor httpContextAccessor)
    {
        private string UserId =>
            httpContextAccessor.HttpContext?.User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "";

        [McpServerTool(Name = "hizmetleri_listele")]
        [Description("Klinikte sunulan tüm hizmetleri, sürelerini ve ücretlerini listeler.")]
        public async Task<string> HizmetleriListele()
        {
            var hizmetler = await hizmetService.ListeleAsync();

            if (!hizmetler.Any())
                return "Henüz kayıtlı hizmet bulunmuyor.";

            var sb = new StringBuilder("Mevcut hizmetler:\n");
            foreach (var h in hizmetler)
                sb.AppendLine($"- ID:{h.Id} | {h.Ad} | {h.SureDakika} dk | {h.Ucret:N2} ₺"
                              + (h.Aciklama != null ? $" | {h.Aciklama}" : ""));

            return sb.ToString();
        }

        [McpServerTool(Name = "uygun_saatler")]
        [Description(
            "Belirli bir tarihte belirli bir hizmet için müsait veteriner " +
            "ve başlangıç saatlerini listeler. " +
            "hizmetId parametresi için önce hizmetleri_listele aracını çağırın.")]
        public async Task<string> UygunSaatler(
            [Description("Hizmet ID numarası (hizmetleri_listele ile öğrenebilirsiniz)")]
            int hizmetId,
            [Description("Randevu tarihi — YYYY-MM-DD formatında (örn. 2026-12-20)")]
            string tarih)
        {
            if (!DateOnly.TryParse(tarih, out var tarihObj))
                return $"Geçersiz tarih formatı: '{tarih}'. YYYY-MM-DD kullanın (örn. 2026-12-20).";

            var hizmet = await hizmetService.BulAsync(hizmetId);
            if (hizmet == null)
                return $"ID={hizmetId} olan hizmet bulunamadı. Önce hizmetleri_listele çağırın.";

            var slotlar = await randevuService.UygunSaatleriGetir(hizmetId, tarihObj);

            if (!slotlar.Any())
                return $"{tarih} tarihinde '{hizmet.Ad}' için müsait saat bulunamadı.";

            var sb = new StringBuilder(
                $"{tarih} tarihinde '{hizmet.Ad}' ({hizmet.SureDakika} dk) için uygun saatler:\n");
            foreach (var s in slotlar)
                sb.AppendLine($"- {s.Saat} | {s.VeterinerAd} (VeterinerID: {s.VeterinerId})");

            sb.AppendLine("\nRandevu oluşturmak için randevu_olustur aracını kullanın.");
            return sb.ToString();
        }

        [McpServerTool(Name = "asi_takvimi")]
        [Description(
            "Giriş yapan kullanıcının belirtilen adlı evcil hayvanının " +
            "geçmiş aşı kayıtlarını ve yaklaşan doz tarihlerini gösterir.")]
        public async Task<string> AsiTakvimi(
            [Description("Evcil hayvanın adı (büyük/küçük harf duyarlı değil)")]
            string hayvanAdi)
        {
            if (string.IsNullOrWhiteSpace(UserId))
                return "Bu araç için giriş yapmanız gerekiyor. Lütfen Bearer token gönderin.";

            var hayvanlar = await asiService.SahibininHayvanlariniBulAsync(hayvanAdi, UserId);

            if (hayvanlar.Count == 0)
                return $"'{hayvanAdi}' adında bir hayvanınız bulunamadı.";

            var bugun = DateOnly.FromDateTime(DateTime.Today);
            var sb    = new StringBuilder();

            if (hayvanlar.Count > 1)
                sb.AppendLine($"'{hayvanAdi}' adında {hayvanlar.Count} hayvanınız var, hepsi listeleniyor.\n");

            foreach (var hayvan in hayvanlar)
                AsiTakvimiYaz(sb, hayvan, await asiService.KayitlariGetirAsync(hayvan.Id), bugun);

            return sb.ToString();
        }

        private static void AsiTakvimiYaz(
            StringBuilder sb, EvcilHayvan hayvan, List<AsiKaydi> asilar, DateOnly bugun)
        {
            if (asilar.Count == 0)
            {
                sb.AppendLine(
                    $"{hayvan.Ad} ({hayvan.Tur}, ID: {hayvan.Id}) için aşı kaydı bulunmuyor. " +
                    "Aşı randevuları aşı kaydı sayılmaz; kaydı aşı yapıldıktan sonra veteriner ekler.\n");
                return;
            }

            sb.AppendLine($"{hayvan.Ad} ({hayvan.Tur}, ID: {hayvan.Id}) aşı takvimi:\n");

            foreach (var a in asilar)
            {
                sb.AppendLine($"• {a.AsiAdi}");
                sb.AppendLine($"  Yapıldığı: {a.YapildigiTarih:dd.MM.yyyy}");

                if (a.SonrakiDozTarihi.HasValue)
                {
                    var sonraki = a.SonrakiDozTarihi.Value;
                    var kalan   = sonraki.DayNumber - bugun.DayNumber;

                    if (kalan < 0)
                        sb.AppendLine($"  Sonraki doz: {sonraki:dd.MM.yyyy} ⚠️ GECİKMİŞ ({-kalan} gün önce yapılmalıydı)");
                    else if (kalan <= 30)
                        sb.AppendLine($"  Sonraki doz: {sonraki:dd.MM.yyyy} ⏰ YAKLAŞIYOR ({kalan} gün kaldı)");
                    else
                        sb.AppendLine($"  Sonraki doz: {sonraki:dd.MM.yyyy} ({kalan} gün kaldı)");
                }
                else
                {
                    sb.AppendLine("  Tekrar doz gerekmez.");
                }

                sb.AppendLine();
            }
        }

        [McpServerTool(Name = "randevu_olustur")]
        [Description(
            "Giriş yapan kullanıcı adına yeni bir randevu oluşturur. " +
            "Çakışma veya kural ihlali varsa nedenini açıklar. " +
            "Önce uygun_saatler aracıyla veterinerId ve tarihSaat değerlerini öğrenin.")]
        public async Task<string> RandevuOlustur(
            [Description("Evcil hayvanın adı (kullanıcının kayıtlı hayvanlarından)")]
            string hayvanAdi,
            [Description("Hizmet ID numarası")]
            int hizmetId,
            [Description("Veteriner ID numarası (uygun_saatler çıktısından alın)")]
            int veterinerId,
            [Description("Randevu başlangıç tarihi ve saati — ISO 8601 (örn. 2026-12-20T10:00:00)")]
            string tarihSaat,
            [Description("Aynı adda birden fazla hayvan varsa hayvanın ID numarası (isteğe bağlı)")]
            int? hayvanId = null)
        {
            if (string.IsNullOrWhiteSpace(UserId))
                return "Bu araç için giriş yapmanız gerekiyor. Lütfen Bearer token gönderin.";

            if (!DateTime.TryParse(tarihSaat, out var baslangic))
                return $"Geçersiz tarih/saat formatı: '{tarihSaat}'. ISO 8601 kullanın (örn. 2026-12-20T10:00:00).";

            var hayvanlar = await asiService.SahibininHayvanlariniBulAsync(hayvanAdi, UserId);
            if (hayvanId.HasValue)
                hayvanlar = hayvanlar.Where(h => h.Id == hayvanId.Value).ToList();

            if (hayvanlar.Count == 0)
                return $"'{hayvanAdi}' adında bir hayvanınız bulunamadı.";

            if (hayvanlar.Count > 1)
                return $"'{hayvanAdi}' adında birden fazla hayvanınız var. hayvanId ile birini seçin:\n"
                     + string.Join("\n", hayvanlar.Select(h => $"- ID: {h.Id} | {h.Ad} | {h.Tur} | {h.Irk}"));

            var hayvan = hayvanlar[0];

            var sonuc = await randevuService.RandevuOlustur(
                hayvan.Id, veterinerId, hizmetId, baslangic, UserId);

            return sonuc.Basarili
                ? $"✅ {sonuc.Mesaj}\nHayvan: {hayvan.Ad} | Tarih: {baslangic:dd.MM.yyyy HH:mm}"
                : $"❌ Randevu oluşturulamadı: {sonuc.Mesaj}";
        }
    }
}
