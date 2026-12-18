using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers
{
    [Authorize]
    public class RandevuController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IRandevuService _randevuService;

        public RandevuController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IRandevuService randevuService)
        {
            _context        = context;
            _userManager    = userManager;
            _randevuService = randevuService;
        }

        public async Task<IActionResult> Index(
            RandevuDurumu? durum,
            DateOnly? baslangicTarih,
            DateOnly? bitisTarih)
        {
            var userId  = _userManager.GetUserId(User) ?? "";
            var isAdmin = User.IsInRole(Roller.Admin);
            var isVet   = User.IsInRole(Roller.Veteriner);

            IQueryable<Randevu> sorgu = _context.Randevular
                .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip!)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet);

            if (isAdmin)
            {
                if (durum.HasValue)
                    sorgu = sorgu.Where(r => r.Durum == durum.Value);
                if (baslangicTarih.HasValue)
                    sorgu = sorgu.Where(r => r.Baslangic >= baslangicTarih.Value.ToDateTime(TimeOnly.MinValue));
                if (bitisTarih.HasValue)
                    sorgu = sorgu.Where(r => r.Baslangic <= bitisTarih.Value.ToDateTime(TimeOnly.MaxValue));
            }
            else if (isVet)
            {
                var vet = await _context.Veterinerler
                    .FirstOrDefaultAsync(v => v.KullaniciId == userId);
                sorgu = vet != null
                    ? sorgu.Where(r => r.VeterinerId == vet.Id)
                    : sorgu.Where(_ => false);
            }
            else
            {
                var hayvanIds = await _context.EvcilHayvanlar
                    .Where(h => h.SahipId == userId)
                    .Select(h => h.Id)
                    .ToListAsync();
                sorgu = sorgu.Where(r => hayvanIds.Contains(r.EvcilHayvanId));
            }

            var liste = await sorgu.OrderByDescending(r => r.Baslangic).ToListAsync();

            ViewBag.SecilenDurum         = durum;
            ViewBag.BaslangicTarih       = baslangicTarih?.ToString("yyyy-MM-dd");
            ViewBag.BitisTarih           = bitisTarih?.ToString("yyyy-MM-dd");
            ViewBag.DurumListesi         = new SelectList(
                Enum.GetValues<RandevuDurumu>().Select(d => new
                {
                    Deger = (int)d,
                    Ad    = d switch
                    {
                        RandevuDurumu.Bekliyor    => "Bekliyor",
                        RandevuDurumu.Onaylandi   => "Onaylandı",
                        RandevuDurumu.Reddedildi  => "Reddedildi",
                        RandevuDurumu.Tamamlandi  => "Tamamlandı",
                        RandevuDurumu.IptalEdildi => "İptal Edildi",
                        _                         => d.ToString()
                    }
                }),
                "Deger", "Ad", (int?)durum);

            return View(liste);
        }

        public async Task<IActionResult> Details(int id)
        {
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip!)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null) return NotFound();

            if (!await RandevuyaErisimVar(randevu))
                return NotFound();

            return View(randevu);
        }

        public async Task<IActionResult> Create()
        {
            await HayvanDropdownDoldur();
            await HizmetDropdownDoldur();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            int evcilHayvanId, int veterinerId, int hizmetId, DateTime baslangic)
        {
            var userId = _userManager.GetUserId(User) ?? "";

            var sonuc = await _randevuService.RandevuOlustur(
                evcilHayvanId, veterinerId, hizmetId, baslangic, userId);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError("", sonuc.Mesaj);
            await HayvanDropdownDoldur(evcilHayvanId);
            await HizmetDropdownDoldur(hizmetId);
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> UygunSaatlerGetirJson(int hizmetId, string tarih)
        {
            if (!DateOnly.TryParse(tarih, out var tarihObj))
                return BadRequest("Geçersiz tarih formatı.");

            var saatler = await _randevuService.UygunSaatleriGetir(hizmetId, tarihObj);
            return Json(saatler);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Iptal(int id)
        {
            var userId = _userManager.GetUserId(User) ?? "";
            var sonuc  = await _randevuService.Iptal(id, userId);

            if (sonuc.Basarili)
                TempData["Basari"] = sonuc.Mesaj;
            else
                TempData["Hata"] = sonuc.Mesaj;

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Onayla(int id)
        {
            var sonuc = await _randevuService.Onayla(id,
                _userManager.GetUserId(User) ?? "", User.IsInRole(Roller.Admin));

            if (!sonuc.Basarili) TempData["Hata"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Reddet(int id)
        {
            var sonuc = await _randevuService.Reddet(id,
                _userManager.GetUserId(User) ?? "", User.IsInRole(Roller.Admin));

            if (!sonuc.Basarili) TempData["Hata"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Tamamla(int id)
        {
            var sonuc = await _randevuService.Tamamla(id,
                _userManager.GetUserId(User) ?? "", User.IsInRole(Roller.Admin));

            if (!sonuc.Basarili) TempData["Hata"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> MuayeneNotuEkle(int id, string muayeneNotu)
        {
            var sonuc = await _randevuService.MuayeneNotuEkle(id, muayeneNotu,
                _userManager.GetUserId(User) ?? "", User.IsInRole(Roller.Admin));

            if (sonuc.Basarili)
                TempData["Basari"] = sonuc.Mesaj;
            else
                TempData["Hata"] = sonuc.Mesaj;

            return RedirectToAction(nameof(Details), new { id });
        }

        private async Task<bool> RandevuyaErisimVar(Randevu randevu)
        {
            if (User.IsInRole(Roller.Admin)) return true;

            var userId = _userManager.GetUserId(User);

            if (User.IsInRole(Roller.Veteriner))
            {
                var vet = await _context.Veterinerler
                    .FirstOrDefaultAsync(v => v.KullaniciId == userId);
                return vet != null && randevu.VeterinerId == vet.Id;
            }

            var hayvan = await _context.EvcilHayvanlar.FindAsync(randevu.EvcilHayvanId);
            return hayvan?.SahipId == userId;
        }

        private async Task HayvanDropdownDoldur(int seciliId = 0)
        {
            var userId   = _userManager.GetUserId(User);
            var hayvanlar = await _context.EvcilHayvanlar
                .Where(h => h.SahipId == userId)
                .ToListAsync();
            ViewBag.EvcilHayvanId = new SelectList(hayvanlar, "Id", "Ad", seciliId);
        }

        private async Task HizmetDropdownDoldur(int seciliId = 0)
        {
            ViewBag.HizmetId = new SelectList(
                await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync(),
                "Id", "Ad", seciliId);
        }
    }
}
