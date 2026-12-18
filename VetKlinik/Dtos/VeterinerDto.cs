namespace VetKlinik.Dtos
{
    public class VeterinerDto
    {
        public int     Id       { get; set; }
        public string  AdSoyad  { get; set; } = "";
        public string? Unvan    { get; set; }
        public string? Telefon  { get; set; }
        public List<string> Uzmanliklar { get; set; } = [];
        public List<string> Hizmetler  { get; set; } = [];
    }
}
