namespace VetKlinik.Models
{
    public class ApiToken
    {
        public int    Id              { get; set; }
        public string KullaniciId    { get; set; } = "";
        public ApplicationUser? Kullanici { get; set; }
        public string TokenHash      { get; set; } = "";
        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
        public string? Etiket        { get; set; }
    }
}
