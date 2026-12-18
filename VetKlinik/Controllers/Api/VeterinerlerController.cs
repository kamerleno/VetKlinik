using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    public class VeterinerlerController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IRandevuService _randevuService;

        public VeterinerlerController(ApplicationDbContext context, IRandevuService randevuService)
        {
            _context        = context;
            _randevuService = randevuService;
        }


        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var veterinerler = await _context.Veterinerler
                .Include(v => v.Uzmanliklar)
                .Include(v => v.Hizmetler)
                .OrderBy(v => v.AdSoyad)
                .Select(v => new VeterinerDto
                {
                    Id          = v.Id,
                    AdSoyad     = v.AdSoyad,
                    Unvan       = v.Unvan,
                    Telefon     = v.Telefon,
                    Uzmanliklar = v.Uzmanliklar.Select(u => u.Ad).ToList(),
                    Hizmetler   = v.Hizmetler.Select(h => h.Ad).ToList()
                })
                .ToListAsync();

            return Ok(veterinerler);
        }


        [HttpGet("uygun")]
        public async Task<IActionResult> UygunBul([FromQuery] int hizmetId, [FromQuery] string tarih)
        {
            if (string.IsNullOrWhiteSpace(tarih))
                return BadRequest("'tarih' parametresi zorunludur (örn. 2026-12-20).");

            if (!DateOnly.TryParse(tarih, out var tarihObj))
                return BadRequest("Geçersiz tarih formatı. Kullanım: YYYY-MM-DD");

            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
                return NotFound($"Hizmet bulunamadı (Id={hizmetId}).");

            var saatler = await _randevuService.UygunSaatleriGetir(hizmetId, tarihObj);

            var dto = saatler.Select(s => new UygunSaatDto
            {
                VeterinerId     = s.VeterinerId,
                VeterinerAd     = s.VeterinerAd,
                Saat            = s.Saat,
                BaslangicZamani = s.BaslangicZamani
            }).ToList();

            return Ok(dto);
        }
    }
}
