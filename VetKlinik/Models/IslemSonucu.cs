namespace VetKlinik.Models
{
    public class IslemSonucu
    {
        public bool   Basarili { get; set; }
        public string Mesaj    { get; set; } = "";

        public static IslemSonucu Basari(string mesaj = "İşlem başarıyla tamamlandı.")
            => new() { Basarili = true,  Mesaj = mesaj };

        public static IslemSonucu Hata(string mesaj)
            => new() { Basarili = false, Mesaj = mesaj };
    }
}
