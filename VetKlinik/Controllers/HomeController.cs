using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;

//vet klinik ana kontrol sayı bütün kontrol işlemleri buradan yapılır. Ana sayfa, gizlilik politikası ve hata sayfası gibi işlemler burada yönetilir.

namespace VetKlinik.Controllers
{
    public class HomeController : Controller
    {
        private readonly IHizmetService _hizmetService;

        public HomeController(IHizmetService hizmetService)
        {
            _hizmetService = hizmetService;
        }

        public async Task<IActionResult> Index()
        {
            var hizmetler = await _hizmetService.ListeleAsync();
            return View(hizmetler);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
