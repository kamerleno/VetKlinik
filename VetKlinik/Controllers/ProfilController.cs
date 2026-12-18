using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Middleware;
using VetKlinik.Models;

namespace VetKlinik.Controllers
{
    [Authorize]
    public class ProfilController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ProfilController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context     = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var userId  = _userManager.GetUserId(User) ?? "";
            var tokenler = await _context.ApiTokenlar
                .Where(t => t.KullaniciId == userId)
                .OrderByDescending(t => t.OlusturmaTarihi)
                .ToListAsync();

            ViewBag.Tokenler = tokenler;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TokenOlustur(string? etiket)
        {
            var userId = _userManager.GetUserId(User) ?? "";

            var rawBytes = RandomNumberGenerator.GetBytes(32);
            var rawToken = Convert.ToBase64String(rawBytes)
                .Replace("+", "-").Replace("/", "_").TrimEnd('=');

            var apiToken = new ApiToken
            {
                KullaniciId     = userId,
                TokenHash       = McpBearerAuthMiddleware.Sha256Hex(rawToken),
                OlusturmaTarihi = DateTime.Now,
                Etiket          = string.IsNullOrWhiteSpace(etiket) ? "Token" : etiket
            };

            _context.ApiTokenlar.Add(apiToken);
            await _context.SaveChangesAsync();

            TempData["YeniToken"] = rawToken;
            TempData["Basari"]    = "Erişim anahtarı oluşturuldu. Aşağıdaki değeri bir yere kaydedin — bir daha gösterilmeyecek.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TokenSil(int id)
        {
            var userId = _userManager.GetUserId(User) ?? "";
            var token  = await _context.ApiTokenlar
                .FirstOrDefaultAsync(t => t.Id == id && t.KullaniciId == userId);

            if (token != null)
            {
                _context.ApiTokenlar.Remove(token);
                await _context.SaveChangesAsync();
                TempData["Basari"] = "Erişim anahtarı silindi.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
