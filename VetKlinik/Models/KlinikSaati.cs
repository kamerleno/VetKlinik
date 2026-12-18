using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class KlinikSaati : IValidatableObject
    {
        public int Id { get; set; }

        [Display(Name = "Gün")]
        public DayOfWeek Gun { get; set; }

        [Display(Name = "Kapalı")]
        public bool Kapali { get; set; }

        [Required(ErrorMessage = "Açılış saati zorunludur.")]
        [DataType(DataType.Time)]
        [Display(Name = "Açılış")]
        public TimeOnly Acilis { get; set; }

        [Required(ErrorMessage = "Kapanış saati zorunludur.")]
        [DataType(DataType.Time)]
        [Display(Name = "Kapanış")]
        public TimeOnly Kapanis { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (!Kapali && Acilis >= Kapanis)
                yield return new ValidationResult(
                    "Açılış saati kapanış saatinden önce olmalıdır.", [nameof(Kapanis)]);
        }

        public static string GunAdi(DayOfWeek gun) => gun switch
        {
            DayOfWeek.Monday    => "Pazartesi",
            DayOfWeek.Tuesday   => "Salı",
            DayOfWeek.Wednesday => "Çarşamba",
            DayOfWeek.Thursday  => "Perşembe",
            DayOfWeek.Friday    => "Cuma",
            DayOfWeek.Saturday  => "Cumartesi",
            DayOfWeek.Sunday    => "Pazar",
            _                   => gun.ToString()
        };
    }
}
