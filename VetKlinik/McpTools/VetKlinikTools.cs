using System.ComponentModel;
using System.Text;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.McpTools
{
    [McpServerToolType]
    public class VetKlinikTools(
        IRandevuService randevuService,
        ApplicationDbContext db,
        IHttpContextAccessor httpContextAccessor)
    {
        private string UserId =>
            httpContextAccessor.HttpContext?.User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "";

        [McpServerTool(Name = "hizmetleri_listele")]
        [Description("Klinikte sunulan tüm hizmetleri, sürelerini ve ücretlerini listeler.")]
        public async Task<string> HizmetleriListele()
        {
            var hizmetler = await db.Hizmetler
                .OrderBy(h => h.Ad)
                .ToListAsync();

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

            var hizmet = await db.Hizmetler.FindAsync(hizmetId);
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

            var hayvan = await db.EvcilHayvanlar
                .Include(h => h.AsiKayitlari)
                .FirstOrDefaultAsync(h =>
                    h.SahipId == UserId &&
                    h.Ad.ToLower() == hayvanAdi.ToLower());

            if (hayvan == null)
                return $"'{hayvanAdi}' adında bir hayvanınız bulunamadı.";

            if (!hayvan.AsiKayitlari.Any())
                return $"{hayvan.Ad} için aşı kaydı bulunmuyor.";

            var bugun = DateOnly.FromDateTime(DateTime.Today);
            var sb    = new StringBuilder($"{hayvan.Ad} ({hayvan.Tur}) aşı takvimi:\n\n");

            foreach (var a in hayvan.AsiKayitlari.OrderByDescending(a => a.YapildigiTarih))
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
                        sb.AppendLine($"  Sonraki doz: {sonraki:dd.MM.yyyy} ⏰ YAKLIŞIYOR ({kalan} gün kaldı)");
                    else
                        sb.AppendLine($"  Sonraki doz: {sonraki:dd.MM.yyyy} ({kalan} gün kaldı)");
                }
                else
                {
                    sb.AppendLine("  Tekrar doz gerekmez.");
                }

                sb.AppendLine();
            }

            return sb.ToString();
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
            string tarihSaat)
        {
            if (string.IsNullOrWhiteSpace(UserId))
                return "Bu araç için giriş yapmanız gerekiyor. Lütfen Bearer token gönderin.";

            if (!DateTime.TryParse(tarihSaat, out var baslangic))
                return $"Geçersiz tarih/saat formatı: '{tarihSaat}'. ISO 8601 kullanın (örn. 2026-12-20T10:00:00).";

            var hayvan = await db.EvcilHayvanlar
                .FirstOrDefaultAsync(h =>
                    h.SahipId == UserId &&
                    h.Ad.ToLower() == hayvanAdi.ToLower());

            if (hayvan == null)
                return $"'{hayvanAdi}' adında bir hayvanınız bulunamadı.";

            var sonuc = await randevuService.RandevuOlustur(
                hayvan.Id, veterinerId, hizmetId, baslangic, UserId);

            return sonuc.Basarili
                ? $"✅ {sonuc.Mesaj}\nHayvan: {hayvan.Ad} | Tarih: {baslangic:dd.MM.yyyy HH:mm}"
                : $"❌ Randevu oluşturulamadı: {sonuc.Mesaj}";
        }
    }
}
