using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;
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
            await FormListeleriniDoldur();
            return View(new RandevuFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RandevuFormViewModel form)
        {
            if (ModelState.IsValid)
            {
                var sonuc = await _randevuService.RandevuOlustur(
                    form.EvcilHayvanId!.Value, form.VeterinerId!.Value, form.HizmetId!.Value,
                    form.Baslangic!.Value, _userManager.GetUserId(User) ?? "");

                if (sonuc.Basarili)
                {
                    TempData["Basari"] = sonuc.Mesaj;
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", sonuc.Mesaj);
            }

            await FormListeleriniDoldur();
            return View(form);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var randevu = await SahipVeyaAdminRandevusu(id);
            if (randevu == null) return NotFound();

            if (randevu.Durum != RandevuDurumu.Bekliyor && randevu.Durum != RandevuDurumu.Onaylandi)
            {
                TempData["Hata"] = "Yalnızca bekleyen veya onaylanan randevular düzenlenebilir.";
                return RedirectToAction(nameof(Details), new { id });
            }

            ViewBag.HayvanAdi = randevu.EvcilHayvan?.Ad;
            await FormListeleriniDoldur();
            return View(new RandevuFormViewModel
            {
                Id            = randevu.Id,
                EvcilHayvanId = randevu.EvcilHayvanId,
                HizmetId      = randevu.HizmetId,
                VeterinerId   = randevu.VeterinerId,
                Tarih         = DateOnly.FromDateTime(randevu.Baslangic),
                Baslangic     = randevu.Baslangic
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, RandevuFormViewModel form)
        {
            if (id != form.Id) return NotFound();
            var randevu = await SahipVeyaAdminRandevusu(id);
            if (randevu == null) return NotFound();

            if (ModelState.IsValid)
            {
                var sonuc = await _randevuService.RandevuGuncelle(
                    id, form.VeterinerId!.Value, form.HizmetId!.Value, form.Baslangic!.Value,
                    _userManager.GetUserId(User) ?? "", User.IsInRole(Roller.Admin));

                if (sonuc.Basarili)
                {
                    TempData["Basari"] = sonuc.Mesaj;
                    return RedirectToAction(nameof(Details), new { id });
                }
                ModelState.AddModelError("", sonuc.Mesaj);
            }

            ViewBag.HayvanAdi = randevu.EvcilHayvan?.Ad;
            await FormListeleriniDoldur();
            return View(form);
        }

        public async Task<IActionResult> Delete(int id)
        {
            var randevu = await SahipVeyaAdminRandevusu(id);
            if (randevu == null) return NotFound();
            return View(randevu);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (await SahipVeyaAdminRandevusu(id) == null) return NotFound();

            var sonuc = await _randevuService.Sil(id,
                _userManager.GetUserId(User) ?? "", User.IsInRole(Roller.Admin));

            TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> UygunSaatlerGetirJson(int hizmetId, string tarih, int? randevuId)
        {
            if (!DateOnly.TryParse(tarih, out var tarihObj))
                return BadRequest("Geçersiz tarih formatı.");

            var saatler = await _randevuService.UygunSaatleriGetir(hizmetId, tarihObj, randevuId);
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

        private async Task<Randevu?> SahipVeyaAdminRandevusu(int id)
        {
            var userId  = _userManager.GetUserId(User);
            var isAdmin = User.IsInRole(Roller.Admin);
            return await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .FirstOrDefaultAsync(r => r.Id == id
                    && (isAdmin || r.EvcilHayvan!.SahipId == userId));
        }

        private async Task FormListeleriniDoldur()
        {
            var userId = _userManager.GetUserId(User);
            ViewBag.Hayvanlar = new SelectList(
                await _context.EvcilHayvanlar.Where(h => h.SahipId == userId).ToListAsync(), "Id", "Ad");
            ViewBag.Hizmetler = new SelectList(
                await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync(), "Id", "Ad");
        }
    }
}
