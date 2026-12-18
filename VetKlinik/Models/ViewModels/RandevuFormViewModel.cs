using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models.ViewModels
{
    public class RandevuFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Evcil hayvan seçin.")]
        [Display(Name = "Evcil Hayvan")]
        public int? EvcilHayvanId { get; set; }

        [Required(ErrorMessage = "Hizmet seçin.")]
        [Display(Name = "Hizmet")]
        public int? HizmetId { get; set; }

        [Required(ErrorMessage = "Tarih seçin.")]
        [DataType(DataType.Date)]
        [Display(Name = "Tarih")]
        public DateOnly? Tarih { get; set; }

        [Required(ErrorMessage = "Uygun saatlerden birini seçin.")]
        public DateTime? Baslangic { get; set; }

        [Required(ErrorMessage = "Veteriner seçin.")]
        public int? VeterinerId { get; set; }
    }
}
