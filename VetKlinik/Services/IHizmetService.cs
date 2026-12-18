using VetKlinik.Models;

namespace VetKlinik.Services
{
    public interface IHizmetService
    {
        Task<List<Hizmet>> ListeleAsync();
        Task<Hizmet?> BulAsync(int id);
    }
}
