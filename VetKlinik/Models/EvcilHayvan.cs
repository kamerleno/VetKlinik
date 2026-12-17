using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetKlinik.Models
{
    public class EvcilHayvan
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Adı")]
        public string Ad { get; set; } = "";

        [Required(ErrorMessage = "Tür zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Türü")]
        public string Tur { get; set; } = "";

        [StringLength(50)]
        [Display(Name = "Irkı")]
        public string? Irk { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Doğum Tarihi")]
        public DateOnly DogumTarihi { get; set; }

        [Range(0.01, 200, ErrorMessage = "Kilo 0.01 – 200 kg arasında olmalı.")]
        [Column(TypeName = "decimal(6,2)")]
        [Display(Name = "Kilo (kg)")]
        public decimal Kilo { get; set; }

        [Display(Name = "Fotoğraf")]
        public string? FotografYolu { get; set; }

        public string SahipId { get; set; } = "";
        public ApplicationUser? Sahip { get; set; }

        public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}