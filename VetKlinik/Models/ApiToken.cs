namespace VetKlinik.Models
{
    public class ApiToken
    {
        public const int VarsayilanGecerlilikGun = 30;

        public int    Id              { get; set; }
        public string KullaniciId    { get; set; } = "";
        public ApplicationUser? Kullanici { get; set; }
        public string TokenHash      { get; set; } = "";
        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

        public DateTime? SonKullanmaTarihi { get; set; } = DateTime.Now.AddDays(VarsayilanGecerlilikGun);
        public string? Etiket        { get; set; }
    }
}
