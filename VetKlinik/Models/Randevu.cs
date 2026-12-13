using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class Randevu
    {
        public int Id { get; set; }

        [Display(Name = "Randevu Tarihi")]
        public DateTime RandevuTarihi { get; set; }

        [Display(Name = "Randevu Saati")]
        public TimeOnly RandevuSaati { get; set; }

        [Display(Name = "Randevu Durumu")]
        public RandevuDurumu Durumu { get; set; }

        public int HizmetId { get; set; }
        public Hizmetler Hizmet { get; set; } = null!;
    }
}
