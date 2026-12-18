using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers
{
    [Authorize(Roles = "Admin")]
    public class UzmanlikAlaniController : Controller
    {
        private readonly ApplicationDbContext _context;

        public UzmanlikAlaniController(ApplicationDbContext context) => _context = context;

        public async Task<IActionResult> Index()
        {
            var alanlar = await _context.UzmanlikAlanlari
                .Include(u => u.Veterinerler)
                .ToListAsync();
            return View(alanlar);
        }

        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(UzmanlikAlani alan)
        {
            if (ModelState.IsValid)
            {
                _context.Add(alan);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(alan);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var alan = await _context.UzmanlikAlanlari.FindAsync(id);
            if (alan == null) return NotFound();
            return View(alan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, UzmanlikAlani alan)
        {
            if (id != alan.Id) return NotFound();
            if (ModelState.IsValid)
            {
                _context.Update(alan);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(alan);
        }

        public async Task<IActionResult> Delete(int id)
        {
            var alan = await _context.UzmanlikAlanlari
                .Include(u => u.Veterinerler)
                .FirstOrDefaultAsync(u => u.Id == id);
            if (alan == null) return NotFound();
            return View(alan);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var alan = await _context.UzmanlikAlanlari
                .Include(u => u.Veterinerler)
                .FirstOrDefaultAsync(u => u.Id == id);
            if (alan == null) return NotFound();

            if (alan.Veterinerler.Any())
            {
                TempData["Hata"] = $"'{alan.Ad}' uzmanlık alanı {alan.Veterinerler.Count} veterinere atanmış. Önce ilişkileri kaldırın.";
                return RedirectToAction(nameof(Delete), new { id });
            }

            _context.UzmanlikAlanlari.Remove(alan);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}
