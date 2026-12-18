using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VetKlinik.Models;

namespace VetKlinik.Areas.Identity.Pages.Account.Manage
{
    [Authorize]
    public class IndexModel(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager) : PageModel
    {
        [Display(Name = "Kullanıcı adı")]
        public string? KullaniciAdi { get; set; }

        [TempData]
        public string? DurumMesaji { get; set; }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public class InputModel
        {
            [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
            [Display(Name = "Telefon numarası")]
            public string? Telefon { get; set; }
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var kullanici = await userManager.GetUserAsync(User);
            if (kullanici == null)
                return NotFound("Kullanıcı bulunamadı.");

            KullaniciAdi  = kullanici.UserName;
            Input.Telefon = kullanici.PhoneNumber;
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var kullanici = await userManager.GetUserAsync(User);
            if (kullanici == null)
                return NotFound("Kullanıcı bulunamadı.");

            KullaniciAdi = kullanici.UserName;
            if (!ModelState.IsValid)
                return Page();

            if (Input.Telefon != kullanici.PhoneNumber)
            {
                var sonuc = await userManager.SetPhoneNumberAsync(kullanici, Input.Telefon);
                if (!sonuc.Succeeded)
                {
                    ModelState.AddModelError(string.Empty, "Telefon numarası kaydedilemedi.");
                    return Page();
                }
            }

            await signInManager.RefreshSignInAsync(kullanici);
            DurumMesaji = "Profiliniz güncellendi.";
            return RedirectToPage();
        }
    }
}
