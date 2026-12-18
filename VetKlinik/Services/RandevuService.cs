using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;

namespace VetKlinik.Services
{
    public class RandevuService : IRandevuService
    {
        private readonly ApplicationDbContext _context;

        public RandevuService(ApplicationDbContext context) => _context = context;

        public async Task<List<UygunSaatViewModel>> UygunSaatleriGetir(
            int hizmetId, DateOnly tarih, int? haricRandevuId = null)
        {
            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null) return new();

            var sure     = TimeSpan.FromMinutes(hizmet.SureDakika);
            var hedefGun = tarih.DayOfWeek;
            var simdi    = DateTime.Now;

            var klinik = await _context.KlinikSaatleri.FirstOrDefaultAsync(k => k.Gun == hedefGun);
            if (klinik == null || klinik.Kapali) return new();

            var veterinerler = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .Include(v => v.MusaitlikSaatleri)
                .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
                .ToListAsync();

            var gunBas = tarih.ToDateTime(TimeOnly.MinValue);
            var gunBit = tarih.ToDateTime(TimeOnly.MaxValue);
            var mevcutRandevular = await _context.Randevular
                .Where(r => r.Baslangic >= gunBas && r.Baslangic <= gunBit
                         && r.Id != haricRandevuId
                         && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi))
                .ToListAsync();

            var sonuclar = new List<UygunSaatViewModel>();

            foreach (var vet in veterinerler)
            {
                var vetRandevular = mevcutRandevular.Where(r => r.VeterinerId == vet.Id).ToList();

                foreach (var musaitlik in vet.MusaitlikSaatleri.Where(m => m.Gun == hedefGun))
                {
                    var slotBas   = tarih.ToDateTime(musaitlik.Baslangic > klinik.Acilis ? musaitlik.Baslangic : klinik.Acilis);
                    var musaitBit = tarih.ToDateTime(musaitlik.Bitis < klinik.Kapanis ? musaitlik.Bitis : klinik.Kapanis);

                    var anlikSlot = slotBas;
                    while (anlikSlot.Add(sure) <= musaitBit)
                    {
                        var slotBit = anlikSlot.Add(sure);

                        if (anlikSlot <= simdi)
                        {
                            anlikSlot = anlikSlot.AddMinutes(15);
                            continue;
                        }

                        bool cakismaVar = vetRandevular.Any(r =>
                        {
                            var b2 = r.Baslangic;
                            var e2 = r.Baslangic.AddMinutes(r.SureDakika);
                            return anlikSlot < e2 && b2 < slotBit;
                        });

                        if (!cakismaVar)
                        {
                            sonuclar.Add(new UygunSaatViewModel
                            {
                                VeterinerId     = vet.Id,
                                VeterinerAd     = $"{vet.Unvan} {vet.AdSoyad}".Trim(),
                                Saat            = anlikSlot.ToString("HH:mm"),
                                BaslangicZamani = anlikSlot
                            });
                        }

                        anlikSlot = anlikSlot.AddMinutes(15);
                    }
                }
            }

            return sonuclar
                .OrderBy(s => s.BaslangicZamani)
                .ThenBy(s => s.VeterinerAd)
                .ToList();
        }

        public async Task<IslemSonucu> RandevuOlustur(
            int evcilHayvanId, int veterinerId, int hizmetId,
            DateTime baslangic, string sahipId)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(evcilHayvanId);
            if (hayvan == null)              return IslemSonucu.Hata("Evcil hayvan bulunamadı.");
            if (hayvan.SahipId != sahipId)   return IslemSonucu.Hata("Bu hayvan size ait değil.");

            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null) return IslemSonucu.Hata("Hizmet bulunamadı.");

            var kural = await KurallariKontrolEt(veterinerId, hizmet, baslangic);
            if (!kural.Basarili) return kural;

            var yeniRandevu = new Randevu
            {
                EvcilHayvanId   = evcilHayvanId,
                VeterinerId     = veterinerId,
                HizmetId        = hizmetId,
                Baslangic       = baslangic,
                SureDakika      = hizmet.SureDakika,
                Ucret           = hizmet.Ucret,
                Durum           = RandevuDurumu.Bekliyor,
                OlusturmaTarihi = DateTime.Now
            };
            _context.Add(yeniRandevu);
            await _context.SaveChangesAsync();

            return IslemSonucu.Basari(
                "Randevunuz başarıyla oluşturuldu. Veteriner onayını bekliyorsunuz.", yeniRandevu);
        }

        public async Task<IslemSonucu> RandevuGuncelle(
            int randevuId, int veterinerId, int hizmetId,
            DateTime baslangic, string kullaniciId, bool isAdmin)
        {
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == randevuId);
            if (randevu == null) return IslemSonucu.Hata("Randevu bulunamadı.");
            if (!isAdmin && randevu.EvcilHayvan?.SahipId != kullaniciId)
                return IslemSonucu.Hata("Bu randevuyu düzenleme yetkiniz yok.");
            if (randevu.Durum != RandevuDurumu.Bekliyor && randevu.Durum != RandevuDurumu.Onaylandi)
                return IslemSonucu.Hata("Yalnızca bekleyen veya onaylanan randevular düzenlenebilir.");

            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null) return IslemSonucu.Hata("Hizmet bulunamadı.");

            var kural = await KurallariKontrolEt(veterinerId, hizmet, baslangic, randevuId);
            if (!kural.Basarili) return kural;

            randevu.VeterinerId = veterinerId;
            randevu.HizmetId    = hizmetId;
            randevu.Baslangic   = baslangic;
            randevu.SureDakika  = hizmet.SureDakika;
            randevu.Ucret       = hizmet.Ucret;
            randevu.Durum       = RandevuDurumu.Bekliyor;
            await _context.SaveChangesAsync();
            return IslemSonucu.Basari("Randevu güncellendi ve yeniden onaya gönderildi.");
        }

        public async Task<IslemSonucu> Sil(int randevuId, string kullaniciId, bool isAdmin)
        {
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == randevuId);
            if (randevu == null) return IslemSonucu.Hata("Randevu bulunamadı.");

            if (!isAdmin)
            {
                if (randevu.EvcilHayvan?.SahipId != kullaniciId)
                    return IslemSonucu.Hata("Bu randevuyu silme yetkiniz yok.");
                if (randevu.Durum == RandevuDurumu.Onaylandi)
                    return IslemSonucu.Hata("Onaylanan randevuyu silmeden önce iptal etmelisiniz.");
                if (randevu.Durum == RandevuDurumu.Tamamlandi)
                    return IslemSonucu.Hata("Tamamlanan randevu hasta geçmişidir, silinemez.");
            }

            _context.Randevular.Remove(randevu);
            await _context.SaveChangesAsync();
            return IslemSonucu.Basari("Randevu silindi.");
        }

        private async Task<IslemSonucu> KurallariKontrolEt(
            int veterinerId, Hizmet hizmet, DateTime baslangic, int? haricRandevuId = null)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .Include(v => v.MusaitlikSaatleri)
                .FirstOrDefaultAsync(v => v.Id == veterinerId);
            if (veteriner == null) return IslemSonucu.Hata("Veteriner bulunamadı.");

            if (!veteriner.Hizmetler.Any(h => h.Id == hizmet.Id))
                return IslemSonucu.Hata($"{veteriner.AdSoyad} bu hizmeti veremiyor.");

            if (baslangic <= DateTime.Now)
                return IslemSonucu.Hata("Geçmiş bir tarihe randevu oluşturamazsınız.");

            var bitis     = baslangic.AddMinutes(hizmet.SureDakika);
            var hedefSaat = TimeOnly.FromDateTime(baslangic);
            var bitisSaat = TimeOnly.FromDateTime(bitis);
            var hedefGun  = baslangic.DayOfWeek;
            var gunAdi    = KlinikSaati.GunAdi(hedefGun);

            var klinik = await _context.KlinikSaatleri.FirstOrDefaultAsync(k => k.Gun == hedefGun);
            if (klinik == null || klinik.Kapali)
                return IslemSonucu.Hata($"Klinik {gunAdi} günü kapalı.");
            if (bitis.Date != baslangic.Date || hedefSaat < klinik.Acilis || bitisSaat > klinik.Kapanis)
                return IslemSonucu.Hata(
                    $"Klinik {gunAdi} günü {klinik.Acilis:HH:mm}–{klinik.Kapanis:HH:mm} saatleri arasında açık.");

            var musait = veteriner.MusaitlikSaatleri.Any(m =>
                m.Gun == hedefGun && m.Baslangic <= hedefSaat && m.Bitis >= bitisSaat);
            if (!musait)
                return IslemSonucu.Hata(
                    $"{veteriner.AdSoyad}, {gunAdi} günü " +
                    $"{hedefSaat:HH:mm}–{bitisSaat:HH:mm} saatlerinde çalışmıyor.");

            var tarihBas = baslangic.Date;
            var tarihBit = tarihBas.AddDays(1);
            var mevcutlar = await _context.Randevular
                .Where(r => r.VeterinerId == veterinerId
                         && r.Id != haricRandevuId
                         && r.Baslangic >= tarihBas && r.Baslangic < tarihBit
                         && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi))
                .ToListAsync();

            var cakisan = mevcutlar.FirstOrDefault(r =>
                baslangic < r.Baslangic.AddMinutes(r.SureDakika) && r.Baslangic < bitis);
            if (cakisan != null)
                return IslemSonucu.Hata(
                    $"Seçilen saat {cakisan.Baslangic:HH:mm}–{cakisan.Bitis:HH:mm} " +
                    "arasındaki randevuyla çakışıyor.");

            return IslemSonucu.Basari();
        }

        public async Task<IslemSonucu> Onayla(int randevuId, string kullaniciId, bool isAdmin)
        {
            var randevu = await _context.Randevular.FindAsync(randevuId);
            if (randevu == null) return IslemSonucu.Hata("Randevu bulunamadı.");
            if (!await VetYetkisiVar(randevu, kullaniciId, isAdmin))
                return IslemSonucu.Hata("Bu randevuyu onaylama yetkiniz yok.");
            if (randevu.Durum != RandevuDurumu.Bekliyor)
                return IslemSonucu.Hata("Yalnızca 'Bekliyor' durumundaki randevular onaylanabilir.");

            randevu.Durum = RandevuDurumu.Onaylandi;
            await _context.SaveChangesAsync();
            return IslemSonucu.Basari("Randevu onaylandı.");
        }

        public async Task<IslemSonucu> Reddet(int randevuId, string kullaniciId, bool isAdmin)
        {
            var randevu = await _context.Randevular.FindAsync(randevuId);
            if (randevu == null) return IslemSonucu.Hata("Randevu bulunamadı.");
            if (!await VetYetkisiVar(randevu, kullaniciId, isAdmin))
                return IslemSonucu.Hata("Bu randevuyu reddetme yetkiniz yok.");
            if (randevu.Durum != RandevuDurumu.Bekliyor)
                return IslemSonucu.Hata("Yalnızca 'Bekliyor' durumundaki randevular reddedilebilir.");

            randevu.Durum = RandevuDurumu.Reddedildi;
            await _context.SaveChangesAsync();
            return IslemSonucu.Basari("Randevu reddedildi.");
        }

        public async Task<IslemSonucu> Tamamla(int randevuId, string kullaniciId, bool isAdmin)
        {
            var randevu = await _context.Randevular.FindAsync(randevuId);
            if (randevu == null) return IslemSonucu.Hata("Randevu bulunamadı.");
            if (!await VetYetkisiVar(randevu, kullaniciId, isAdmin))
                return IslemSonucu.Hata("Bu randevuyu tamamlama yetkiniz yok.");
            if (randevu.Durum != RandevuDurumu.Onaylandi)
                return IslemSonucu.Hata("Yalnızca 'Onaylandı' durumundaki randevular tamamlanabilir.");

            randevu.Durum = RandevuDurumu.Tamamlandi;
            await _context.SaveChangesAsync();
            return IslemSonucu.Basari("Randevu tamamlandı olarak işaretlendi.");
        }

        public async Task<IslemSonucu> MuayeneNotuEkle(int randevuId, string not,
            string kullaniciId, bool isAdmin)
        {
            var randevu = await _context.Randevular.FindAsync(randevuId);
            if (randevu == null) return IslemSonucu.Hata("Randevu bulunamadı.");
            if (!await VetYetkisiVar(randevu, kullaniciId, isAdmin))
                return IslemSonucu.Hata("Bu randevuya not ekleme yetkiniz yok.");
            if (randevu.Durum != RandevuDurumu.Tamamlandi)
                return IslemSonucu.Hata("Muayene notu yalnızca tamamlanan randevuya girilebilir.");
            if (not?.Length > 2000)
                return IslemSonucu.Hata("Muayene notu en fazla 2000 karakter olabilir.");

            randevu.MuayeneNotu = not;
            await _context.SaveChangesAsync();
            return IslemSonucu.Basari("Muayene notu kaydedildi.");
        }

        public async Task<IslemSonucu> Iptal(int randevuId, string sahipId)
        {
            var randevu = await _context.Randevular.FindAsync(randevuId);
            if (randevu == null) return IslemSonucu.Hata("Randevu bulunamadı.");

            var hayvan = await _context.EvcilHayvanlar.FindAsync(randevu.EvcilHayvanId);
            if (hayvan == null || hayvan.SahipId != sahipId)
                return IslemSonucu.Hata("Bu randevuyu iptal etme yetkiniz yok.");

            if (randevu.Durum != RandevuDurumu.Bekliyor && randevu.Durum != RandevuDurumu.Onaylandi)
                return IslemSonucu.Hata("Bu durumdaki randevu iptal edilemez.");

            randevu.Durum = RandevuDurumu.IptalEdildi;
            await _context.SaveChangesAsync();
            return IslemSonucu.Basari("Randevu iptal edildi.");
        }

        private async Task<bool> VetYetkisiVar(Randevu randevu, string kullaniciId, bool isAdmin)
        {
            if (isAdmin) return true;
            var vet = await _context.Veterinerler
                .FirstOrDefaultAsync(v => v.KullaniciId == kullaniciId);
            return vet != null && randevu.VeterinerId == vet.Id;
        }

    }
}
