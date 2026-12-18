using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VetKlinik.Models;

namespace VetKlinik.Areas.Identity.Pages.Account.Manage
{
    [Authorize]
    public class ChangePasswordModel(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager) : PageModel
    {
        [TempData]
        public string? DurumMesaji { get; set; }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public class InputModel
        {
            [Required(ErrorMessage = "Mevcut şifre zorunludur.")]
            [DataType(DataType.Password)]
            [Display(Name = "Mevcut şifre")]
            public string MevcutSifre { get; set; } = "";

            [Required(ErrorMessage = "Yeni şifre zorunludur.")]
            [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az {2}, en fazla {1} karakter olmalıdır.")]
            [DataType(DataType.Password)]
            [Display(Name = "Yeni şifre")]
            public string YeniSifre { get; set; } = "";

            [DataType(DataType.Password)]
            [Display(Name = "Yeni şifre (tekrar)")]
            [Compare(nameof(YeniSifre), ErrorMessage = "Şifreler eşleşmiyor.")]
            public string? YeniSifreTekrar { get; set; }
        }

        public void OnGet() { }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
                return Page();

            var kullanici = await userManager.GetUserAsync(User);
            if (kullanici == null)
                return NotFound("Kullanıcı bulunamadı.");

            var sonuc = await userManager.ChangePasswordAsync(
                kullanici, Input.MevcutSifre, Input.YeniSifre);

            if (!sonuc.Succeeded)
            {
                var sifreYanlis = sonuc.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.PasswordMismatch));
                ModelState.AddModelError(string.Empty,
                    sifreYanlis ? "Mevcut şifre hatalı." : "Şifre değiştirilemedi.");
                return Page();
            }

            await signInManager.RefreshSignInAsync(kullanici);
            DurumMesaji = "Şifreniz değiştirildi.";
            return RedirectToPage();
        }
    }
}
