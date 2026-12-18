using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers
{
    [Authorize]
    public class EvcilHayvanController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;
        private readonly IAsiService _asiService;

        private static readonly string[] _izinliUzantilar = [".jpg", ".jpeg", ".png", ".gif", ".webp"];

        public EvcilHayvanController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment env,
            IAsiService asiService)
        {
            _context     = context;
            _userManager = userManager;
            _env         = env;
            _asiService  = asiService;
        }

        private async Task<string?> FotografKaydet(IFormFile dosya)
        {
            var uzanti = Path.GetExtension(dosya.FileName).ToLower();
            if (!_izinliUzantilar.Contains(uzanti))
            {
                ModelState.AddModelError("FotografYolu",
                    "Yalnızca resim dosyaları yüklenebilir (jpg, jpeg, png, gif, webp).");
                return null;
            }
            if (dosya.Length > 2 * 1024 * 1024)
            {
                ModelState.AddModelError("FotografYolu", "Fotoğraf boyutu en fazla 2 MB olabilir.");
                return null;
            }

            var klasor   = Path.Combine(_env.WebRootPath, "uploads");
            Directory.CreateDirectory(klasor);
            var dosyaAdi = $"{Guid.NewGuid()}{uzanti}";
            var tam      = Path.Combine(klasor, dosyaAdi);
            await using var stream = System.IO.File.Create(tam);
            await dosya.CopyToAsync(stream);
            return $"/uploads/{dosyaAdi}";
        }

        public async Task<IActionResult> Index()
        {
            var userId  = _userManager.GetUserId(User);
            var isAdmin = User.IsInRole(Roller.Admin);

            var hayvanlar = await _context.EvcilHayvanlar
                .Where(h => isAdmin || h.SahipId == userId)
                .Include(h => h.Sahip)
                .Include(h => h.AsiKayitlari)
                .Include(h => h.Randevular)
                .ToListAsync();
            return View(hayvanlar);
        }

        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(EvcilHayvan hayvan, IFormFile? fotograf)
        {
            ModelState.Remove("FotografYolu");
            if (fotograf != null)
                hayvan.FotografYolu = await FotografKaydet(fotograf);

            if (ModelState.IsValid)
            {
                hayvan.SahipId = _userManager.GetUserId(User) ?? "";
                _context.Add(hayvan);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(hayvan);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var hayvan = await HayvanBul(id);
            if (hayvan == null) return NotFound();
            return View(hayvan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, EvcilHayvan hayvan, IFormFile? fotograf)
        {
            if (id != hayvan.Id) return NotFound();

            var mevcut = await _context.EvcilHayvanlar
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == id);
            if (mevcut == null) return NotFound();

            var userId  = _userManager.GetUserId(User);
            var isAdmin = User.IsInRole(Roller.Admin);
            if (!isAdmin && mevcut.SahipId != userId) return Forbid();

            ModelState.Remove("FotografYolu");
            if (fotograf != null)
                hayvan.FotografYolu = await FotografKaydet(fotograf);
            else
                hayvan.FotografYolu = mevcut.FotografYolu;

            if (ModelState.IsValid)
            {
                hayvan.SahipId = mevcut.SahipId;
                try
                {
                    _context.Update(hayvan);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.EvcilHayvanlar.Any(h => h.Id == id)) return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(hayvan);
        }

        public async Task<IActionResult> Details(int id)
        {
            var hayvan = await _context.EvcilHayvanlar
                .Include(h => h.Sahip)
                .Include(h => h.Randevular).ThenInclude(r => r.Veteriner)
                .Include(h => h.Randevular).ThenInclude(r => r.Hizmet)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hayvan == null) return NotFound();

            var userId  = _userManager.GetUserId(User);
            var isAdmin = User.IsInRole(Roller.Admin);
            var isVet   = User.IsInRole(Roller.Veteriner);
            if (!isAdmin && !isVet && hayvan.SahipId != userId) return NotFound();

            hayvan.AsiKayitlari = await _asiService.KayitlariGetirAsync(id);
            return View(hayvan);
        }

        public async Task<IActionResult> Delete(int id)
        {
            var hayvan = await HayvanBul(id);
            if (hayvan == null) return NotFound();
            return View(hayvan);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var hayvan = await _context.EvcilHayvanlar
                .Include(h => h.Randevular)
                .FirstOrDefaultAsync(h => h.Id == id);
            if (hayvan == null) return NotFound();

            var userId  = _userManager.GetUserId(User);
            var isAdmin = User.IsInRole(Roller.Admin);
            if (!isAdmin && hayvan.SahipId != userId) return Forbid();

            if (hayvan.Randevular.Any())
            {
                TempData["Hata"] = $"'{hayvan.Ad}' adlı hayvanın {hayvan.Randevular.Count} randevu kaydı var. Önce randevuları silin.";
                return RedirectToAction(nameof(Delete), new { id });
            }

            _context.EvcilHayvanlar.Remove(hayvan);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private async Task<EvcilHayvan?> HayvanBul(int id)
        {
            var userId  = _userManager.GetUserId(User);
            var isAdmin = User.IsInRole(Roller.Admin);
            return await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h => h.Id == id && (isAdmin || h.SahipId == userId));
        }
    }
}
