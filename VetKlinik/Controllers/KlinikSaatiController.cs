using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers
{
    public class KlinikSaatiController : Controller
    {
        private readonly ApplicationDbContext _context;

        public KlinikSaatiController(ApplicationDbContext context) => _context = context;

        public async Task<IActionResult> Index()
        {
            var saatler = await _context.KlinikSaatleri.ToListAsync();
            return View(saatler.OrderBy(s => ((int)s.Gun + 6) % 7).ToList());
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var saat = await _context.KlinikSaatleri.FindAsync(id);
            if (saat == null) return NotFound();
            return View(saat);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, KlinikSaati form)
        {
            var saat = await _context.KlinikSaatleri.FindAsync(id);
            if (saat == null || id != form.Id) return NotFound();

            form.Gun = saat.Gun;
            if (!ModelState.IsValid) return View(form);

            saat.Kapali  = form.Kapali;
            saat.Acilis  = form.Acilis;
            saat.Kapanis = form.Kapanis;
            await _context.SaveChangesAsync();

            TempData["Basari"] = $"{KlinikSaati.GunAdi(saat.Gun)} günü çalışma saatleri güncellendi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
