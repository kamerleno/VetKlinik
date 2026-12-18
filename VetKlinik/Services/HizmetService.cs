using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services
{
    public class HizmetService : IHizmetService
    {
        private readonly ApplicationDbContext _context;

        public HizmetService(ApplicationDbContext context) => _context = context;

        public Task<List<Hizmet>> ListeleAsync()
            => _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();

        public async Task<Hizmet?> BulAsync(int id)
            => await _context.Hizmetler.FindAsync(id);
    }
}
