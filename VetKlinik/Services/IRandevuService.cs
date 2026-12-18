using VetKlinik.Models;
using VetKlinik.Models.ViewModels;

namespace VetKlinik.Services
{
    public interface IRandevuService
    {
        Task<List<UygunSaatViewModel>> UygunSaatleriGetir(int hizmetId, DateOnly tarih, int? haricRandevuId = null);

        Task<IslemSonucu> RandevuOlustur(
            int      evcilHayvanId,
            int      veterinerId,
            int      hizmetId,
            DateTime baslangic,
            string   sahipId);

        Task<IslemSonucu> RandevuGuncelle(
            int      randevuId,
            int      veterinerId,
            int      hizmetId,
            DateTime baslangic,
            string   kullaniciId,
            bool     isAdmin);

        Task<IslemSonucu> Sil(int randevuId, string kullaniciId, bool isAdmin);
        Task<IslemSonucu> Onayla(int randevuId, string kullaniciId, bool isAdmin);
        Task<IslemSonucu> Reddet(int randevuId, string kullaniciId, bool isAdmin);
        Task<IslemSonucu> Tamamla(int randevuId, string kullaniciId, bool isAdmin);
        Task<IslemSonucu> MuayeneNotuEkle(int randevuId, string not, string kullaniciId, bool isAdmin);
        Task<IslemSonucu> Iptal(int randevuId, string sahipId);
    }
}
