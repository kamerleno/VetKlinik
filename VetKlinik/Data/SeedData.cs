using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data
{
    public static class SeedData
    {
        public const string AdminOgrenciNo = "B241210093";

        public static async Task InitializeAsync(IServiceProvider services)
        {
            var context     = services.GetRequiredService<ApplicationDbContext>();
            var roleMgr     = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userMgr     = services.GetRequiredService<UserManager<ApplicationUser>>();

            await context.Database.MigrateAsync();

            foreach (var rol in new[] { Roller.Admin, Roller.Veteriner, Roller.Uye })
            {
                if (!await roleMgr.RoleExistsAsync(rol))
                    await roleMgr.CreateAsync(new IdentityRole(rol));
            }

            string adminEmail = $"{AdminOgrenciNo}@sakarya.edu.tr";
            if (await userMgr.FindByEmailAsync(adminEmail) == null)
            {
                var admin = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email    = adminEmail,
                    AdSoyad  = "Admin",
                    EmailConfirmed = true
                };
                var sonuc = await userMgr.CreateAsync(admin, "sau");
                if (sonuc.Succeeded)
                    await userMgr.AddToRoleAsync(admin, Roller.Admin);
            }

            if (!context.UzmanlikAlanlari.Any())
            {
                context.UzmanlikAlanlari.AddRange(
                    new UzmanlikAlani { Ad = "Genel Veterinerlik" },
                    new UzmanlikAlani { Ad = "Kardiyoloji" },
                    new UzmanlikAlani { Ad = "Ortopedi" }
                );
                await context.SaveChangesAsync();
            }

            if (!context.Hizmetler.Any())
            {
                context.Hizmetler.AddRange(
                    new Hizmet { Ad = "Genel Muayene",  Aciklama = "Kapsamlı sağlık kontrolü",    SureDakika = 30, Ucret = 500  },
                    new Hizmet { Ad = "Aşı",            Aciklama = "Koruyucu aşılama",             SureDakika = 15, Ucret = 350  },
                    new Hizmet { Ad = "Diş Temizliği",  Aciklama = "Profesyonel ağız bakımı",      SureDakika = 60, Ucret = 800  },
                    new Hizmet { Ad = "Kısırlaştırma",  Aciklama = "Cerrahi sterilizasyon",        SureDakika = 90, Ucret = 2500 }
                );
                await context.SaveChangesAsync();
            }

            if (!context.KlinikSaatleri.Any())
            {
                foreach (var gun in Enum.GetValues<DayOfWeek>())
                {
                    var cumartesi = gun == DayOfWeek.Saturday;
                    context.KlinikSaatleri.Add(new KlinikSaati
                    {
                        Gun     = gun,
                        Kapali  = gun == DayOfWeek.Sunday,
                        Acilis  = cumartesi ? new TimeOnly(10, 0) : new TimeOnly(9, 0),
                        Kapanis = cumartesi ? new TimeOnly(14, 0) : new TimeOnly(18, 0)
                    });
                }
                await context.SaveChangesAsync();
            }

            if (!context.Veterinerler.Any())
            {
                var tumUzmanliklar = await context.UzmanlikAlanlari.ToListAsync();
                var tumHizmetler   = await context.Hizmetler.ToListAsync();

                const string vet1Email = "drmehmet.yilmaz@sakarya.edu.tr";
                var vet1Kullanici = await userMgr.FindByEmailAsync(vet1Email);
                if (vet1Kullanici == null)
                {
                    vet1Kullanici = new ApplicationUser { UserName = vet1Email, Email = vet1Email, AdSoyad = "Mehmet Yılmaz", EmailConfirmed = true };
                    var s = await userMgr.CreateAsync(vet1Kullanici, "sau");
                    if (s.Succeeded) await userMgr.AddToRoleAsync(vet1Kullanici, Roller.Veteriner);
                }
                context.Veterinerler.Add(new Veteriner
                {
                    AdSoyad      = "Mehmet Yılmaz",
                    Unvan        = "Vet. Hek.",
                    Telefon      = "0530-555-0001",
                    KullaniciId  = vet1Kullanici.Id,
                    FotografYolu = "/uploads/veteriner/veteriner2.jpg",
                    Uzmanliklar  = new List<UzmanlikAlani> { tumUzmanliklar[0] },
                    Hizmetler    = tumHizmetler,
                    MusaitlikSaatleri = new List<MusaitlikSaati>
                    {
                        new() { Gun = DayOfWeek.Monday,    Baslangic = new TimeOnly(9,0), Bitis = new TimeOnly(17,0) },
                        new() { Gun = DayOfWeek.Tuesday,   Baslangic = new TimeOnly(9,0), Bitis = new TimeOnly(17,0) },
                        new() { Gun = DayOfWeek.Wednesday, Baslangic = new TimeOnly(9,0), Bitis = new TimeOnly(17,0) },
                        new() { Gun = DayOfWeek.Thursday,  Baslangic = new TimeOnly(9,0), Bitis = new TimeOnly(17,0) },
                        new() { Gun = DayOfWeek.Friday,    Baslangic = new TimeOnly(9,0), Bitis = new TimeOnly(17,0) },
                    }
                });

                const string vet2Email = "drayse.demir@sakarya.edu.tr";
                var vet2Kullanici = await userMgr.FindByEmailAsync(vet2Email);
                if (vet2Kullanici == null)
                {
                    vet2Kullanici = new ApplicationUser { UserName = vet2Email, Email = vet2Email, AdSoyad = "Ayşe Demir", EmailConfirmed = true };
                    var s = await userMgr.CreateAsync(vet2Kullanici, "sau");
                    if (s.Succeeded) await userMgr.AddToRoleAsync(vet2Kullanici, Roller.Veteriner);
                }
                context.Veterinerler.Add(new Veteriner
                {
                    AdSoyad      = "Ayşe Demir",
                    Unvan        = "Dr. Vet. Hek.",
                    Telefon      = "0530-555-0002",
                    KullaniciId  = vet2Kullanici.Id,
                    FotografYolu = "/uploads/veteriner/veretiner1.jpg",
                    Uzmanliklar  = tumUzmanliklar.Count > 1 ? new List<UzmanlikAlani> { tumUzmanliklar[1] } : new(),
                    Hizmetler    = tumHizmetler.Take(2).ToList(),
                    MusaitlikSaatleri = new List<MusaitlikSaati>
                    {
                        new() { Gun = DayOfWeek.Monday,    Baslangic = new TimeOnly(9,0), Bitis = new TimeOnly(13,0) },
                        new() { Gun = DayOfWeek.Wednesday, Baslangic = new TimeOnly(9,0), Bitis = new TimeOnly(13,0) },
                        new() { Gun = DayOfWeek.Friday,    Baslangic = new TimeOnly(9,0), Bitis = new TimeOnly(13,0) },
                    }
                });

                const string vet3Email = "drcan.ozturk@sakarya.edu.tr";
                var vet3Kullanici = await userMgr.FindByEmailAsync(vet3Email);
                if (vet3Kullanici == null)
                {
                    vet3Kullanici = new ApplicationUser { UserName = vet3Email, Email = vet3Email, AdSoyad = "Can Öztürk", EmailConfirmed = true };
                    var s = await userMgr.CreateAsync(vet3Kullanici, "sau");
                    if (s.Succeeded) await userMgr.AddToRoleAsync(vet3Kullanici, Roller.Veteriner);
                }
                context.Veterinerler.Add(new Veteriner
                {
                    AdSoyad      = "Can Öztürk",
                    Unvan        = "Uzm. Vet. Hek.",
                    Telefon      = "0530-555-0003",
                    KullaniciId  = vet3Kullanici.Id,
                    FotografYolu = "/uploads/veteriner/veteriner3.jpg",
                    Uzmanliklar  = tumUzmanliklar.Count > 2 ? new List<UzmanlikAlani> { tumUzmanliklar[2] } : new(),
                    Hizmetler    = tumHizmetler.TakeLast(2).ToList(),
                    MusaitlikSaatleri = new List<MusaitlikSaati>
                    {
                        new() { Gun = DayOfWeek.Tuesday,   Baslangic = new TimeOnly(10,0), Bitis = new TimeOnly(18,0) },
                        new() { Gun = DayOfWeek.Thursday,  Baslangic = new TimeOnly(10,0), Bitis = new TimeOnly(18,0) },
                        new() { Gun = DayOfWeek.Saturday,  Baslangic = new TimeOnly(10,0), Bitis = new TimeOnly(14,0) },
                    }
                });

                await context.SaveChangesAsync();
            }

            if (!context.EvcilHayvanlar.Any())
            {
                const string uye1Email = "ayse.kaya@gmail.com";
                var uye1 = await userMgr.FindByEmailAsync(uye1Email);
                if (uye1 == null)
                {
                    uye1 = new ApplicationUser { UserName = uye1Email, Email = uye1Email, AdSoyad = "Ayşe Kaya", EmailConfirmed = true };
                    var s = await userMgr.CreateAsync(uye1, "sau");
                    if (s.Succeeded) await userMgr.AddToRoleAsync(uye1, Roller.Uye);
                }

                const string uye2Email = "ali.yilmaz@gmail.com";
                var uye2 = await userMgr.FindByEmailAsync(uye2Email);
                if (uye2 == null)
                {
                    uye2 = new ApplicationUser { UserName = uye2Email, Email = uye2Email, AdSoyad = "Ali Yılmaz", EmailConfirmed = true };
                    var s = await userMgr.CreateAsync(uye2, "sau");
                    if (s.Succeeded) await userMgr.AddToRoleAsync(uye2, Roller.Uye);
                }

                context.EvcilHayvanlar.AddRange(
                    new EvcilHayvan
                    {
                        Ad = "Tekir", Tur = "Kedi", Irk = "Tekir",
                        DogumTarihi = new DateOnly(2021, 3, 15), Kilo = 4.2m,
                        SahipId = uye1!.Id, FotografYolu = "/uploads/hayvan/kedi1.jpg"
                    },
                    new EvcilHayvan
                    {
                        Ad = "Karamel", Tur = "Köpek", Irk = "Golden Retriever",
                        DogumTarihi = new DateOnly(2020, 7, 20), Kilo = 28.5m,
                        SahipId = uye1.Id, FotografYolu = "/uploads/hayvan/kopek1.jpg"
                    },
                    new EvcilHayvan
                    {
                        Ad = "Fındık", Tur = "Tavşan", Irk = "Lop",
                        DogumTarihi = new DateOnly(2023, 1, 5), Kilo = 1.8m,
                        SahipId = uye1.Id, FotografYolu = "/uploads/hayvan/tavsan1.jpg"
                    },
                    new EvcilHayvan
                    {
                        Ad = "Minnoş", Tur = "Kedi", Irk = "British Shorthair",
                        DogumTarihi = new DateOnly(2022, 5, 10), Kilo = 5.1m,
                        SahipId = uye2!.Id, FotografYolu = "/uploads/hayvan/kedi2.jpg"
                    },
                    new EvcilHayvan
                    {
                        Ad = "Kral", Tur = "Kuş", Irk = "Karga",
                        DogumTarihi = new DateOnly(2020, 9, 3), Kilo = 0.6m,
                        SahipId = uye2.Id, FotografYolu = "/uploads/hayvan/karga1.jpg"
                    },
                    new EvcilHayvan
                    {
                        Ad = "Papatya", Tur = "Kuş", Irk = "Ördek",
                        DogumTarihi = new DateOnly(2022, 4, 18), Kilo = 1.2m,
                        SahipId = uye2.Id, FotografYolu = "/uploads/hayvan/ordek1.jpg"
                    },
                    new EvcilHayvan
                    {
                        Ad = "Pati", Tur = "Diğer", Irk = "Ayı",
                        DogumTarihi = new DateOnly(2019, 11, 25), Kilo = 95.0m,
                        SahipId = uye2.Id, FotografYolu = "/uploads/hayvan/ayı1.jpg"
                    }
                );
                await context.SaveChangesAsync();
            }
        }
    }
}
