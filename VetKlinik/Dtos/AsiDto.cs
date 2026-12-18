namespace VetKlinik.Dtos
{
    public class AsiDto
    {
        public int      Id              { get; set; }
        public string   AsiAdi          { get; set; } = "";
        public DateOnly YapildigiTarih  { get; set; }
        public DateOnly? SonrakiDozTarihi { get; set; }
        public bool     YaklasiSon      { get; set; }
    }
}
