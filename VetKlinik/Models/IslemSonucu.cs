namespace VetKlinik.Models
{
    public class IslemSonucu
    {
        public bool   Basarili { get; set; }
        public string Mesaj    { get; set; } = "";

        public Randevu? Randevu { get; set; }

        public static IslemSonucu Basari(string mesaj = "İşlem başarıyla tamamlandı.", Randevu? randevu = null)
            => new() { Basarili = true,  Mesaj = mesaj, Randevu = randevu };

        public static IslemSonucu Hata(string mesaj)
            => new() { Basarili = false, Mesaj = mesaj };
    }
}
