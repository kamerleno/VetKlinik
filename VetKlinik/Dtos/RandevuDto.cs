namespace VetKlinik.Dtos
{
    public class RandevuDto
    {
        public int      Id         { get; set; }
        public DateTime Baslangic  { get; set; }
        public int      SureDakika { get; set; }
        public decimal  Ucret      { get; set; }
        public string   Durum      { get; set; } = "";
    }
}
