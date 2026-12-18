using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Dtos
{
    public class RandevuOlusturDto
    {
        [Required] public int      EvcilHayvanId { get; set; }
        [Required] public int      VeterinerId   { get; set; }
        [Required] public int      HizmetId      { get; set; }
        [Required] public DateTime Baslangic     { get; set; }
    }
}
