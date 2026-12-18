namespace VetKlinik.Models.ViewModels
{
    public class AdminPanelViewModel
    {
        public int ToplamUye        { get; set; }
        public int ToplamVeteriner  { get; set; }
        public int ToplamHayvan     { get; set; }
        public int BekleyenRandevu  { get; set; }
        public int BugunRandevuSayisi { get; set; }

        public List<Randevu> BugunRandevulari { get; set; } = [];
    }
}
