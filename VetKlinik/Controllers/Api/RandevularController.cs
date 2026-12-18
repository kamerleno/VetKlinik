using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class RandevularController : ControllerBase
    {
        private readonly IRandevuService _randevuService;
        private readonly UserManager<ApplicationUser> _userManager;

        public RandevularController(
            IRandevuService randevuService,
            UserManager<ApplicationUser> userManager)
        {
            _randevuService = randevuService;
            _userManager    = userManager;
        }





        [HttpPost]
        public async Task<IActionResult> Create([FromBody] RandevuOlusturDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = _userManager.GetUserId(User) ?? "";

            var sonuc = await _randevuService.RandevuOlustur(
                dto.EvcilHayvanId,
                dto.VeterinerId,
                dto.HizmetId,
                dto.Baslangic,
                userId);

            if (!sonuc.Basarili)
                return BadRequest(new { hata = sonuc.Mesaj });

            var randevu = sonuc.Randevu!;
            return StatusCode(StatusCodes.Status201Created, new RandevuDto
            {
                Id         = randevu.Id,
                Baslangic  = randevu.Baslangic,
                SureDakika = randevu.SureDakika,
                Ucret      = randevu.Ucret,
                Durum      = randevu.Durum.ToString()
            });
        }
    }
}
