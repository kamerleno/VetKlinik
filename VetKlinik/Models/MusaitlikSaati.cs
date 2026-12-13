using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class MusaitlikSaati
    {
        public int Id { get; set; }

        [Display(Name = "Gün")]
        public DayOfWeek Gun { get; set; }

        [Display(Name = "Başlangıç Saati")]
        public TimeOnly Baslangic { get; set; }

        [Display(Name = "Bitiş Saati")]
        public TimeOnly Bitis { get; set; }

        public int VeterinerId { get; set; }
        public Veteriner Veteriner { get; set; } = null!;
    }
}