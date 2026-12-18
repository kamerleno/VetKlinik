namespace VetKlinik.Dtos
{
    public class UygunSaatDto
    {
        public int      VeterinerId     { get; set; }
        public string   VeterinerAd     { get; set; } = "";
        public string   Saat            { get; set; } = "";
        public DateTime BaslangicZamani { get; set; }
    }
}
