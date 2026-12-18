using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models.ViewModels
{
    public class VeterinerFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ad soyad zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = "";

        [StringLength(30)]
        [Display(Name = "Unvan")]
        public string? Unvan { get; set; }

        [Phone(ErrorMessage = "Geçerli bir telefon girin.")]
        [Display(Name = "Telefon")]
        public string? Telefon { get; set; }

        public string? FotografYolu { get; set; }

        [Display(Name = "Uzmanlık Alanları")]
        public List<int> SecilenUzmanlikIds { get; set; } = new();

        [Display(Name = "Verebileceği Hizmetler")]
        public List<int> SecilenHizmetIds { get; set; } = new();

        public List<CheckboxItem> UzmanlikSecenekleri { get; set; } = new();
        public List<CheckboxItem> HizmetSecenekleri   { get; set; } = new();
    }

    public class CheckboxItem
    {
        public int    Id     { get; set; }
        public string Ad     { get; set; } = "";
        public bool   Secili { get; set; }
    }
}
