using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class RaporlarController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public RaporlarController(ApplicationDbContext context) => _context = context;





        [HttpGet("hizmetler")]
        public async Task<IActionResult> HizmetRaporu(
            [FromQuery] DateOnly? baslangic,
            [FromQuery] DateOnly? bitis)
        {
            var sorgu = _context.Randevular
                .Include(r => r.Hizmet)
                .Where(r => r.Durum == RandevuDurumu.Tamamlandi
                         || r.Durum == RandevuDurumu.Onaylandi);

            if (baslangic.HasValue)
                sorgu = sorgu.Where(r =>
                    r.Baslangic >= baslangic.Value.ToDateTime(TimeOnly.MinValue));

            if (bitis.HasValue)
                sorgu = sorgu.Where(r =>
                    r.Baslangic <= bitis.Value.ToDateTime(TimeOnly.MaxValue));

            var rapor = await sorgu
                .GroupBy(r => r.Hizmet!.Ad)
                .Select(g => new RaporDto
                {
                    HizmetAdi     = g.Key,
                    RandevuSayisi = g.Count(),
                    ToplamCiro    = g.Sum(r => r.Ucret)
                })
                .OrderByDescending(r => r.ToplamCiro)
                .ToListAsync();

            return Ok(rapor);
        }
    }
}
