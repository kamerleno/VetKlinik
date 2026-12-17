using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetKlinik.Models
{
    public class Randevu
    {
        public int Id { get; set; }

        [Display(Name = "Tarih / Saat")]
        public DateTime Baslangic { get; set; }

        [Display(Name = "Süre (dk)")]
        public int SureDakika { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        [Display(Name = "Ücret (₺)")]
        public decimal Ucret { get; set; }

        [Display(Name = "Durum")]
        public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

        [StringLength(2000)]
        [Display(Name = "Muayene Notu")]
        public string? MuayeneNotu { get; set; }

        [Display(Name = "Oluşturulma")]
        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }

        [Display(Name = "Veteriner")]
        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        [Display(Name = "Hizmet")]
        public int HizmetId { get; set; }
        public Hizmet? Hizmet { get; set; }

        [NotMapped]
        public DateTime Bitis => Baslangic.AddMinutes(SureDakika);
    }
}