using VetKlinik.Models;

namespace VetKlinik.Services
{
    public interface IAsiService
    {
        Task<List<AsiKaydi>> KayitlariGetirAsync(int evcilHayvanId);
        Task<List<EvcilHayvan>> SahibininHayvanlariniBulAsync(string hayvanAdi, string sahipId);
        Task<IslemSonucu> EkleAsync(AsiKaydi asi);
        Task<IslemSonucu> GuncelleAsync(int id, AsiKaydi asi);
        Task<IslemSonucu> SilAsync(int id);
    }
}
