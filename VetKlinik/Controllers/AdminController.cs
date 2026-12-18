using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;

namespace VetKlinik.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context     = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var bugunBas = DateTime.Today;
            var bugunBit = bugunBas.AddDays(1);

            var uyeRolId = (await _context.Roles
                .FirstOrDefaultAsync(r => r.Name == Roller.Uye))?.Id ?? "";
            var toplamUye = await _context.UserRoles
                .CountAsync(ur => ur.RoleId == uyeRolId);

            var vm = new AdminPanelViewModel
            {
                ToplamUye       = toplamUye,
                ToplamVeteriner = await _context.Veterinerler.CountAsync(),
                ToplamHayvan    = await _context.EvcilHayvanlar.CountAsync(),
                BekleyenRandevu = await _context.Randevular
                    .CountAsync(r => r.Durum == RandevuDurumu.Bekliyor),
                BugunRandevuSayisi = await _context.Randevular
                    .CountAsync(r => r.Baslangic >= bugunBas && r.Baslangic < bugunBit),
                BugunRandevulari = await _context.Randevular
                    .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip!)
                    .Include(r => r.Veteriner)
                    .Include(r => r.Hizmet)
                    .Where(r => r.Baslangic >= bugunBas && r.Baslangic < bugunBit)
                    .OrderBy(r => r.Baslangic)
                    .ToListAsync()
            };

            return View(vm);
        }
    }
}
