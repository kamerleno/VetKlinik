using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class AsiKaydi
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Aşı Adı")]
        public string AsiAdi { get; set; } = "";

        [DataType(DataType.Date)]
        [Display(Name = "Yapıldığı Tarih")]
        public DateOnly YapildigiTarih { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Sonraki Doz")]
        public DateOnly? SonrakiDozTarihi { get; set; }

        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }
    }
}