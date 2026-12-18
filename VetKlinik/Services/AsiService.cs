using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services
{
    public class AsiService : IAsiService
    {
        private readonly ApplicationDbContext _context;

        public AsiService(ApplicationDbContext context) => _context = context;

        public Task<EvcilHayvan?> SahibininHayvaniniBulAsync(string hayvanAdi, string sahipId)
            => _context.EvcilHayvanlar
                .Include(h => h.AsiKayitlari)
                .FirstOrDefaultAsync(h =>
                    h.SahipId == sahipId &&
                    h.Ad.ToLower() == hayvanAdi.ToLower());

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
