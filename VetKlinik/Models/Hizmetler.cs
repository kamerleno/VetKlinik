using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetKlinik.Models
{
    public class Hizmetler
    {
        public int Id { get; set; }
        [Required(ErrorMessage = "Hizmet adı zorunludur.")]
        [StringLength(100, ErrorMessage = "En fazla 100 karakter.")]
        [Display(Name = "Hizmet Adı")]
        public string Ad { get; set; } = "";

        [StringLength(500)]
        [Display(Name = "Açıklama")]
        public string? Aciklama { get; set; }

        [Range(5, 480, ErrorMessage = "Süre 5–480 dakika arasında olmalı.")]
        [Display(Name = "Süre (dk)")]
        public int SureDakika { get; set; }

        [Range(0, 100000, ErrorMessage = "Geçerli bir ücret girin.")]
        [Column(TypeName = "decimal(10,2)")]
        [Display(Name = "Ücret (₺)")]
        public decimal Ucret { get; set; }

        public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}
