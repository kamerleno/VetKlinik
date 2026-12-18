using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class EvcilHayvanlarController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public EvcilHayvanlarController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context     = context;
            _userManager = userManager;
        }


        [HttpGet("{id}/asilar")]
        public async Task<IActionResult> GetAsilar(int id)
        {
            var hayvan = await _context.EvcilHayvanlar
                .Include(h => h.AsiKayitlari)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hayvan == null) return NotFound("Evcil hayvan bulunamadı.");

            var userId  = _userManager.GetUserId(User) ?? "";
            var isAdmin = User.IsInRole(Roller.Admin);
            var isVet   = User.IsInRole(Roller.Veteriner);

            if (!isAdmin && !isVet && hayvan.SahipId != userId)
                return Forbid();

            var bugun = DateOnly.FromDateTime(DateTime.Today);

            var dto = hayvan.AsiKayitlari
                .OrderByDescending(a => a.YapildigiTarih)
                .Select(a => new AsiDto
                {
                    Id               = a.Id,
                    AsiAdi           = a.AsiAdi,
                    YapildigiTarih   = a.YapildigiTarih,
                    SonrakiDozTarihi = a.SonrakiDozTarihi,
                    YaklasiSon       = a.SonrakiDozTarihi.HasValue
                                       && a.SonrakiDozTarihi.Value >= bugun
                                       && a.SonrakiDozTarihi.Value <= bugun.AddDays(30)
                })
                .ToList();

            return Ok(dto);
        }
    }
}
