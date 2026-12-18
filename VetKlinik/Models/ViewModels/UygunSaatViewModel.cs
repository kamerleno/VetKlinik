namespace VetKlinik.Models.ViewModels
{
    public class UygunSaatViewModel
    {
        public int      VeterinerId     { get; set; }
        public string   VeterinerAd     { get; set; } = "";
        public string   Saat            { get; set; } = "";
        public DateTime BaslangicZamani { get; set; }
    }
}
