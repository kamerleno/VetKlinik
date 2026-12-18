using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers
{
    [Authorize(Roles = "Admin,Veteriner")]
    public class AsiKaydiController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IAsiService _asiService;

        public AsiKaydiController(ApplicationDbContext context, IAsiService asiService)
        {
            _context    = context;
            _asiService = asiService;
        }

        public IActionResult Create(int hayvanId)
        {
            ViewBag.EvcilHayvanId = hayvanId;
            return View(new AsiKaydi { EvcilHayvanId = hayvanId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AsiKaydi asi)
        {
            ModelState.Remove(nameof(asi.EvcilHayvan));
            if (!ModelState.IsValid)
            {
                ViewBag.EvcilHayvanId = asi.EvcilHayvanId;
                return View(asi);
            }

            var sonuc = await _asiService.EkleAsync(asi);
            if (!sonuc.Basarili)
            {
                ModelState.AddModelError("", sonuc.Mesaj);
                ViewBag.EvcilHayvanId = asi.EvcilHayvanId;
                return View(asi);
            }

            TempData["Basari"] = sonuc.Mesaj;
            return RedirectToAction("Details", "EvcilHayvan", new { id = asi.EvcilHayvanId });
        }

        public async Task<IActionResult> Edit(int id)
        {
            var asi = await _context.AsiKayitlari.FindAsync(id);
            if (asi == null) return NotFound();
            return View(asi);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AsiKaydi asi)
        {
            if (id != asi.Id) return NotFound();
            ModelState.Remove(nameof(asi.EvcilHayvan));
            if (!ModelState.IsValid) return View(asi);

            var sonuc = await _asiService.GuncelleAsync(id, asi);
            if (!sonuc.Basarili)
            {
                ModelState.AddModelError("", sonuc.Mesaj);
                return View(asi);
            }

            TempData["Basari"] = sonuc.Mesaj;
            return RedirectToAction("Details", "EvcilHayvan", new { id = asi.EvcilHayvanId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var asi = await _context.AsiKayitlari.FindAsync(id);
            if (asi == null) return RedirectToAction("Index", "EvcilHayvan");

            int hayvanId = asi.EvcilHayvanId;
            await _asiService.SilAsync(id);
            return RedirectToAction("Details", "EvcilHayvan", new { id = hayvanId });
        }
    }
}
