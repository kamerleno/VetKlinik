using VetKlinik.Models;

namespace VetKlinik.Services
{
    public interface IAsiService
    {
        Task<IslemSonucu> EkleAsync(AsiKaydi asi);
        Task<IslemSonucu> GuncelleAsync(int id, AsiKaydi asi);
        Task<IslemSonucu> SilAsync(int id);
    }
}
