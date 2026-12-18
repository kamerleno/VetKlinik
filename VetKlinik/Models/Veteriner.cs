using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class Veteriner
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

        [Display(Name = "Fotoğraf")]
        public string? FotografYolu { get; set; }

        public string? KullaniciId { get; set; }
        public ApplicationUser? Kullanici { get; set; }

        public ICollection<UzmanlikAlani> Uzmanliklar { get; set; } = new List<UzmanlikAlani>();
        public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
        public ICollection<MusaitlikSaati> MusaitlikSaatleri { get; set; } = new List<MusaitlikSaati>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}