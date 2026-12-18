using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services
{
    public class AsiService : IAsiService
    {
        private static readonly CultureInfo TurkceKultur = CultureInfo.GetCultureInfo("tr-TR");

        private readonly ApplicationDbContext _context;

        public AsiService(ApplicationDbContext context) => _context = context;

        public Task<List<AsiKaydi>> KayitlariGetirAsync(int evcilHayvanId)
            => _context.AsiKayitlari
                .AsNoTracking()
                .Where(a => a.EvcilHayvanId == evcilHayvanId)
                .OrderByDescending(a => a.YapildigiTarih)
                .ToListAsync();

        public async Task<List<EvcilHayvan>> SahibininHayvanlariniBulAsync(string hayvanAdi, string sahipId)
        {
            var hayvanlar = await _context.EvcilHayvanlar
                .AsNoTracking()
                .Where(h => h.SahipId == sahipId)
                .OrderBy(h => h.Id)
                .ToListAsync();

            var aranan = KucukHarf(hayvanAdi);
            var tamEslesen = hayvanlar.Where(h => KucukHarf(h.Ad) == aranan).ToList();
            if (tamEslesen.Count > 0) return tamEslesen;

            var sadeAranan = Sadelestir(hayvanAdi);
            return hayvanlar.Where(h => Sadelestir(h.Ad) == sadeAranan).ToList();
        }

        private static string KucukHarf(string metin)
            => metin.Trim().Normalize(NormalizationForm.FormC).ToLower(TurkceKultur);

        private static string Sadelestir(string metin)
        {
            var harfler = KucukHarf(metin)
                .Replace('ı', 'i')
                .Normalize(NormalizationForm.FormD)
                .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark);
            return string.Concat(harfler);
        }

        public async Task<IslemSonucu> EkleAsync(AsiKaydi asi)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(asi.EvcilHayvanId);
            if (hayvan == null)
                return IslemSonucu.Hata("Evcil hayvan bulunamadı.");

            _context.AsiKayitlari.Add(asi);
            await _context.SaveChangesAsync();
            return IslemSonucu.Basari("Aşı kaydı eklendi.");
        }

        public async Task<IslemSonucu> GuncelleAsync(int id, AsiKaydi asi)
        {
            if (id != asi.Id)
                return IslemSonucu.Hata("Geçersiz kayıt.");

            var mevcut = await _context.AsiKayitlari.FindAsync(id);
            if (mevcut == null)
                return IslemSonucu.Hata("Aşı kaydı bulunamadı.");

            mevcut.AsiAdi           = asi.AsiAdi;
            mevcut.YapildigiTarih   = asi.YapildigiTarih;
            mevcut.SonrakiDozTarihi = asi.SonrakiDozTarihi;
            await _context.SaveChangesAsync();
            return IslemSonucu.Basari("Aşı kaydı güncellendi.");
        }

        public async Task<IslemSonucu> SilAsync(int id)
        {
            var asi = await _context.AsiKayitlari.FindAsync(id);
            if (asi == null)
                return IslemSonucu.Hata("Aşı kaydı bulunamadı.");

            _context.AsiKayitlari.Remove(asi);
            await _context.SaveChangesAsync();
            return IslemSonucu.Basari("Aşı kaydı silindi.");
        }
    }
}
