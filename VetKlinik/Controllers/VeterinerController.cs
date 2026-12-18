using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;

namespace VetKlinik.Controllers
{
    public class VeterinerController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        private static readonly string[] _izinliUzantilar = [".jpg", ".jpeg", ".png", ".gif", ".webp"];

        public VeterinerController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env     = env;
        }

        private async Task<string?> FotografKaydet(IFormFile dosya)
        {
            var uzanti = Path.GetExtension(dosya.FileName).ToLower();
            if (!_izinliUzantilar.Contains(uzanti))
            {
                ModelState.AddModelError("FotografYolu", "Yalnızca resim dosyası yüklenebilir.");
                return null;
            }
            if (dosya.Length > 2 * 1024 * 1024)
            {
                ModelState.AddModelError("FotografYolu", "Fotoğraf en fazla 2 MB olabilir.");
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
            var veterinerler = await _context.Veterinerler
                .Include(v => v.Uzmanliklar)
                .Include(v => v.Hizmetler)
                .ToListAsync();
            return View(veterinerler);
        }

        public async Task<IActionResult> Details(int id)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Uzmanliklar)
                .Include(v => v.Hizmetler)
                .Include(v => v.MusaitlikSaatleri)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (veteriner == null) return NotFound();
            return View(veteriner);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            return View(await FormViewModelOlustur(null));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(VeterinerFormViewModel vm, IFormFile? fotograf)
        {
            ModelState.Remove("FotografYolu");
            string? fotografYolu = null;
            if (fotograf != null)
                fotografYolu = await FotografKaydet(fotograf);

            if (!ModelState.IsValid)
            {
                await DoldurSecenekler(vm);
                return View(vm);
            }

            var veteriner = new Veteriner
            {
                AdSoyad      = vm.AdSoyad,
                Unvan        = vm.Unvan,
                Telefon      = vm.Telefon,
                FotografYolu = fotografYolu,
                Uzmanliklar  = await _context.UzmanlikAlanlari
                    .Where(u => vm.SecilenUzmanlikIds.Contains(u.Id)).ToListAsync(),
                Hizmetler    = await _context.Hizmetler
                    .Where(h => vm.SecilenHizmetIds.Contains(h.Id)).ToListAsync()
            };

            _context.Add(veteriner);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Uzmanliklar)
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (veteriner == null) return NotFound();

            return View(await FormViewModelOlustur(veteriner));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, VeterinerFormViewModel vm, IFormFile? fotograf)
        {
            if (id != vm.Id) return NotFound();

            ModelState.Remove("FotografYolu");
            if (!ModelState.IsValid)
            {
                await DoldurSecenekler(vm);
                return View(vm);
            }

            var veteriner = await _context.Veterinerler
                .Include(v => v.Uzmanliklar)
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (veteriner == null) return NotFound();

            veteriner.AdSoyad = vm.AdSoyad;
            veteriner.Unvan   = vm.Unvan;
            veteriner.Telefon = vm.Telefon;

            if (fotograf != null)
                veteriner.FotografYolu = await FotografKaydet(fotograf);

            veteriner.Uzmanliklar.Clear();
            veteriner.Hizmetler.Clear();
            veteriner.Uzmanliklar = await _context.UzmanlikAlanlari
                .Where(u => vm.SecilenUzmanlikIds.Contains(u.Id)).ToListAsync();
            veteriner.Hizmetler = await _context.Hizmetler
                .Where(h => vm.SecilenHizmetIds.Contains(h.Id)).ToListAsync();

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id });
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Randevular)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (veteriner == null) return NotFound();
            return View(veteriner);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Randevular)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (veteriner == null) return NotFound();

            if (veteriner.Randevular.Any())
            {
                TempData["Hata"] = $"'{veteriner.AdSoyad}' veterinerinin {veteriner.Randevular.Count} randevu kaydı var. Önce randevuları silin.";
                return RedirectToAction(nameof(Delete), new { id });
            }

            _context.Veterinerler.Remove(veteriner);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> MusaitlikEkle(int veterinerId, DayOfWeek gun,
            TimeOnly baslangic, TimeOnly bitis)
        {
            var veteriner = await _context.Veterinerler.FindAsync(veterinerId);
            if (veteriner == null) return NotFound();

            if (baslangic >= bitis)
            {
                TempData["Hata"] = "Başlangıç saati bitiş saatinden önce olmalıdır.";
                return RedirectToAction(nameof(Details), new { id = veterinerId });
            }

            _context.MusaitlikSaatleri.Add(new MusaitlikSaati
            {
                VeterinerId = veterinerId,
                Gun         = gun,
                Baslangic   = baslangic,
                Bitis       = bitis
            });
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id = veterinerId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> MusaitlikSil(int musaitlikId, int veterinerId)
        {
            var saati = await _context.MusaitlikSaatleri.FindAsync(musaitlikId);
            if (saati != null)
            {
                _context.MusaitlikSaatleri.Remove(saati);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Details), new { id = veterinerId });
        }

        private async Task<VeterinerFormViewModel> FormViewModelOlustur(Veteriner? veteriner)
        {
            var tumUzmanliklar = await _context.UzmanlikAlanlari.ToListAsync();
            var tumHizmetler   = await _context.Hizmetler.ToListAsync();

            return new VeterinerFormViewModel
            {
                Id           = veteriner?.Id ?? 0,
                AdSoyad      = veteriner?.AdSoyad ?? "",
                Unvan        = veteriner?.Unvan,
                Telefon      = veteriner?.Telefon,
                FotografYolu = veteriner?.FotografYolu,
                SecilenUzmanlikIds = veteriner?.Uzmanliklar.Select(u => u.Id).ToList() ?? new(),
                SecilenHizmetIds   = veteriner?.Hizmetler.Select(h => h.Id).ToList()   ?? new(),
                UzmanlikSecenekleri = tumUzmanliklar.Select(u => new CheckboxItem
                {
                    Id     = u.Id,
                    Ad     = u.Ad,
                    Secili = veteriner?.Uzmanliklar.Any(x => x.Id == u.Id) ?? false
                }).ToList(),
                HizmetSecenekleri = tumHizmetler.Select(h => new CheckboxItem
                {
                    Id     = h.Id,
                    Ad     = $"{h.Ad} ({h.SureDakika} dk · {h.Ucret:N0} ₺)",
                    Secili = veteriner?.Hizmetler.Any(x => x.Id == h.Id) ?? false
                }).ToList()
            };
        }

        private async Task DoldurSecenekler(VeterinerFormViewModel vm)
        {
            var tumUzmanliklar = await _context.UzmanlikAlanlari.ToListAsync();
            var tumHizmetler   = await _context.Hizmetler.ToListAsync();

            vm.UzmanlikSecenekleri = tumUzmanliklar.Select(u => new CheckboxItem
            {
                Id = u.Id, Ad = u.Ad, Secili = vm.SecilenUzmanlikIds.Contains(u.Id)
            }).ToList();
            vm.HizmetSecenekleri = tumHizmetler.Select(h => new CheckboxItem
            {
                Id = h.Id,
                Ad = $"{h.Ad} ({h.SureDakika} dk · {h.Ucret:N0} ₺)",
                Secili = vm.SecilenHizmetIds.Contains(h.Id)
            }).ToList();
        }
    }
}
