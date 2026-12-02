using System.Globalization;
using BusTicket.Modeller;
using Microsoft.Data.Sqlite;

namespace BusTicket.Veri;

// Tüm veritabanı işlemleri bu sınıfta yapılır.
// Bütün sorgular parametreli yazılmıştır (SQL Injection'a karşı).
public static class Veritabani
{
    // Veritabanı dosyası uygulamanın çalıştığı klasörde tutulur, kapatınca silinmez.
    private static readonly string DosyaYolu = Path.Combine(AppContext.BaseDirectory, "busticket.db");

    // Tarihler veritabanında bu biçimde metin olarak saklanır (sıralanabilir).
    private const string TarihFormati = "yyyy-MM-dd HH:mm";

    // ----------------------------------------------------------------
    // Yardımcı metotlar
    // ----------------------------------------------------------------

    private static SqliteConnection BaglantiAc()
    {
        var baglanti = new SqliteConnection($"Data Source={DosyaYolu}");
        baglanti.Open();

        // SQLite'ta yabancı anahtar kontrolü her bağlantıda açılmalıdır.
        using var komut = baglanti.CreateCommand();
        komut.CommandText = "PRAGMA foreign_keys = ON;";
        komut.ExecuteNonQuery();

        return baglanti;
    }

    private static string TarihYaz(DateTime tarih) => tarih.ToString(TarihFormati, CultureInfo.InvariantCulture);

    private static DateTime TarihOku(string metin) => DateTime.ParseExact(metin, TarihFormati, CultureInfo.InvariantCulture);

    // ----------------------------------------------------------------
    // Kurulum
    // ----------------------------------------------------------------

    // Tabloları oluşturur, veritabanı boşsa örnek verileri ekler.
    public static void Hazirla()
    {
        using var baglanti = BaglantiAc();

        using (var komut = baglanti.CreateCommand())
        {
            komut.CommandText = @"
                CREATE TABLE IF NOT EXISTS Kullanicilar (
                    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
                    AdSoyad   TEXT NOT NULL,
                    Email     TEXT NOT NULL UNIQUE,
                    SifreHash TEXT NOT NULL,
                    Rol       TEXT NOT NULL DEFAULT 'Kullanici'
                );

                CREATE TABLE IF NOT EXISTS Firmalar (
                    Id       INTEGER PRIMARY KEY AUTOINCREMENT,
                    FirmaAdi TEXT NOT NULL UNIQUE
                );

                CREATE TABLE IF NOT EXISTS Seferler (
                    Id           INTEGER PRIMARY KEY AUTOINCREMENT,
                    FirmaId      INTEGER NOT NULL REFERENCES Firmalar(Id),
                    Nereden      TEXT NOT NULL,
                    Nereye       TEXT NOT NULL,
                    KalkisZamani TEXT NOT NULL,
                    SureDakika   INTEGER NOT NULL,
                    Fiyat        REAL NOT NULL,
                    KoltukSayisi INTEGER NOT NULL
                );

                -- UNIQUE(SeferId, KoltukNo): aynı seferde aynı koltuk iki kez satılamaz.
                -- ON DELETE RESTRICT: bileti olan sefer silinemez.
                CREATE TABLE IF NOT EXISTS Biletler (
                    Id              INTEGER PRIMARY KEY AUTOINCREMENT,
                    KullaniciId     INTEGER NOT NULL REFERENCES Kullanicilar(Id),
                    SeferId         INTEGER NOT NULL REFERENCES Seferler(Id) ON DELETE RESTRICT,
                    KoltukNo        INTEGER NOT NULL,
                    SatinAlmaTarihi TEXT NOT NULL,
                    Fiyat           REAL NOT NULL,
                    UNIQUE (SeferId, KoltukNo)
                );";
            komut.ExecuteNonQuery();
        }

        using (var komut = baglanti.CreateCommand())
        {
            komut.CommandText = "SELECT COUNT(*) FROM Firmalar";
            long firmaSayisi = (long)komut.ExecuteScalar();
            if (firmaSayisi == 0)
                KullaniciVeFirmalariEkle(baglanti);
        }

        // Bu haftanın (Pazartesi–Pazar) seferleri yoksa oluştur.
        // Böylece uygulama hangi hafta açılırsa açılsın aranacak sefer bulunur.
        HaftalikSeferleriOlustur(baglanti);
    }

    // Bu haftanın Pazartesi günü
    public static DateTime HaftaBaslangici
    {
        get
        {
            DateTime bugun = DateTime.Today;
            int fark = ((int)bugun.DayOfWeek + 6) % 7;   // Pazartesi = 0 ... Pazar = 6
            return bugun.AddDays(-fark);
        }
    }

    // Bu haftanın Pazar günü
    public static DateTime HaftaBitisi => HaftaBaslangici.AddDays(6);

    private const string DemoEmail = "demo@busticket.com";
    private const string OrnekYolcuEmail = "ornek@busticket.com";
    private const string OneCikanFirma = "Mert Turizm";

    // İlk çalıştırmada örnek kullanıcıları ve firmaları ekler.
    private static void KullaniciVeFirmalariEkle(SqliteConnection baglanti)
    {
        using var islem = baglanti.BeginTransaction();

        void OrnekKullaniciEkle(string ad, string email, string sifre, string rol)
        {
            using var k = baglanti.CreateCommand();
            k.Transaction = islem;
            k.CommandText = "INSERT INTO Kullanicilar (AdSoyad, Email, SifreHash, Rol) VALUES (@ad, @email, @hash, @rol)";
            k.Parameters.AddWithValue("@ad", ad);
            k.Parameters.AddWithValue("@email", email);
            k.Parameters.AddWithValue("@hash", SifreYardimcisi.Hashle(sifre));
            k.Parameters.AddWithValue("@rol", rol);
            k.ExecuteNonQuery();
        }

        OrnekKullaniciEkle("Sistem Yöneticisi", "admin@busticket.com", "Admin123!", "Admin");
        OrnekKullaniciEkle("Demo Yolcu", DemoEmail, "Demo123!", "Kullanici");
        // Örnek satışlar için kullanılan, giriş yapılamayan (rastgele şifreli) kullanıcı
        OrnekKullaniciEkle("Örnek Yolcu", OrnekYolcuEmail, Guid.NewGuid().ToString(), "Kullanici");

        string[] firmaAdlari = { OneCikanFirma, "Anadolu Turizm", "Lacivert Seyahat", "Ege Ekspres", "Karadeniz Yolları", "Başkent Tur", "Akdeniz Hatları" };
        foreach (string ad in firmaAdlari)
        {
            using var k = baglanti.CreateCommand();
            k.Transaction = islem;
            k.CommandText = "INSERT INTO Firmalar (FirmaAdi) VALUES (@ad)";
            k.Parameters.AddWithValue("@ad", ad);
            k.ExecuteNonQuery();
        }

        islem.Commit();
    }

    // Şehirlerin yaklaşık koordinatları (enlem, boylam). Sefer süresi ve fiyatı mesafeden hesaplanır.
    private static readonly Dictionary<string, (double Enlem, double Boylam)> Koordinatlar = new()
    {
        ["Adana"] = (37.00, 35.32),  ["Ankara"] = (39.93, 32.86),    ["Antalya"] = (36.89, 30.71),
        ["Bursa"] = (40.19, 29.06),  ["Eskişehir"] = (39.78, 30.52), ["İstanbul"] = (41.01, 28.98),
        ["İzmir"] = (38.42, 27.14),  ["Kocaeli"] = (40.77, 29.92),   ["Konya"] = (37.87, 32.48),
        ["Samsun"] = (41.29, 36.33), ["Trabzon"] = (41.00, 39.72)
    };

    // İki şehir arasındaki yaklaşık karayolu mesafesi (km)
    private static double MesafeHesapla(string sehir1, string sehir2)
    {
        static double Radyan(double derece) => derece * Math.PI / 180;

        var (enlem1, boylam1) = Koordinatlar[sehir1];
        var (enlem2, boylam2) = Koordinatlar[sehir2];
        double dEnlem = Radyan(enlem2 - enlem1);
        double dBoylam = Radyan(boylam2 - boylam1);

        // Haversine formülü ile kuş uçuşu mesafe
        double a = Math.Pow(Math.Sin(dEnlem / 2), 2) +
                   Math.Cos(Radyan(enlem1)) * Math.Cos(Radyan(enlem2)) * Math.Pow(Math.Sin(dBoylam / 2), 2);
        double kusUcusu = 6371 * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

        return kusUcusu * 1.3; // Yollar düz olmadığı için yaklaşık %30 eklenir
    }

    private static int KullaniciIdGetir(SqliteConnection baglanti, string email)
    {
        using var komut = baglanti.CreateCommand();
        komut.CommandText = "SELECT Id FROM Kullanicilar WHERE Email = @email";
        komut.Parameters.AddWithValue("@email", email);
        object sonuc = komut.ExecuteScalar();
        return sonuc == null ? 0 : Convert.ToInt32(sonuc);
    }

    // Bu haftanın seferi olmayan her günü için, tüm şehir çiftleri arasında
    // günde 3 sefer ve bu seferlere örnek satışlar oluşturur.
    private static void HaftalikSeferleriOlustur(SqliteConnection baglanti)
    {
        int ornekId = KullaniciIdGetir(baglanti, OrnekYolcuEmail);
        int demoId = KullaniciIdGetir(baglanti, DemoEmail);
        List<Firma> firmalar = FirmalariGetir();
        if (ornekId == 0 || firmalar.Count == 0)
            return;

        // Mert Turizm seferlerin yaklaşık beşte birini yapar ve daha dolu gider (en yüksek ciro)
        Firma oneCikan = firmalar.FirstOrDefault(f => f.FirmaAdi == OneCikanFirma);
        List<Firma> digerFirmalar = firmalar.Where(f => f != oneCikan).ToList();
        if (digerFirmalar.Count == 0)
            digerFirmalar = firmalar;

        bool demoBiletiVar;
        using (var k = baglanti.CreateCommand())
        {
            k.CommandText = "SELECT COUNT(*) FROM Biletler WHERE KullaniciId = @id";
            k.Parameters.AddWithValue("@id", demoId);
            demoBiletiVar = demoId == 0 || (long)k.ExecuteScalar() > 0;
        }

        string[] saatler = { "07:30", "09:00", "11:30", "14:00", "17:30", "20:00", "23:00" };
        int[] koltukSecenekleri = { 30, 36, 39 };
        var rastgele = new Random();

        using var islem = baglanti.BeginTransaction();

        using var gunKomutu = baglanti.CreateCommand();
        gunKomutu.Transaction = islem;
        gunKomutu.CommandText = "SELECT COUNT(*) FROM Seferler WHERE KalkisZamani >= @baslangic AND KalkisZamani < @bitis";

        using var seferKomutu = baglanti.CreateCommand();
        seferKomutu.Transaction = islem;
        seferKomutu.CommandText = @"INSERT INTO Seferler (FirmaId, Nereden, Nereye, KalkisZamani, SureDakika, Fiyat, KoltukSayisi)
                                    VALUES (@firma, @nereden, @nereye, @kalkis, @sure, @fiyat, @koltuk); SELECT last_insert_rowid();";

        using var biletKomutu = baglanti.CreateCommand();
        biletKomutu.Transaction = islem;
        biletKomutu.CommandText = @"INSERT INTO Biletler (KullaniciId, SeferId, KoltukNo, SatinAlmaTarihi, Fiyat)
                                    VALUES (@kullanici, @sefer, @koltuk, @tarih, @fiyat)";

        for (int gun = 0; gun < 7; gun++)
        {
            DateTime tarih = HaftaBaslangici.AddDays(gun);

            // O gün için zaten sefer varsa dokunma
            gunKomutu.Parameters.Clear();
            gunKomutu.Parameters.AddWithValue("@baslangic", TarihYaz(tarih));
            gunKomutu.Parameters.AddWithValue("@bitis", TarihYaz(tarih.AddDays(1)));
            if ((long)gunKomutu.ExecuteScalar() > 0)
                continue;

            foreach (string nereden in Sefer.Sehirler)
            {
                foreach (string nereye in Sefer.Sehirler)
                {
                    if (nereden == nereye)
                        continue;

                    // Ortalama 70 km/sa hız; süre 15 dakikaya, fiyat 25 TL'ye yuvarlanır
                    double km = MesafeHesapla(nereden, nereye);
                    int sure = Math.Max(60, (int)Math.Round(km / 70 * 60 / 15) * 15);
                    int temelFiyat = Math.Max(150, (int)Math.Round(km * 1.4 / 25) * 25);

                    var gunlukSaatler = saatler.OrderBy(_ => rastgele.Next()).Take(3).OrderBy(s => s);
                    foreach (string saat in gunlukSaatler)
                    {
                        bool oneCikanMi = oneCikan != null && rastgele.Next(100) < 20;
                        Firma firma = oneCikanMi ? oneCikan : digerFirmalar[rastgele.Next(digerFirmalar.Count)];

                        DateTime kalkis = tarih + TimeSpan.Parse(saat, CultureInfo.InvariantCulture);
                        decimal fiyat = temelFiyat + rastgele.Next(-1, 4) * 25 + (oneCikanMi ? 50 : 0);
                        int koltukSayisi = koltukSecenekleri[rastgele.Next(koltukSecenekleri.Length)];

                        seferKomutu.Parameters.Clear();
                        seferKomutu.Parameters.AddWithValue("@firma", firma.Id);
                        seferKomutu.Parameters.AddWithValue("@nereden", nereden);
                        seferKomutu.Parameters.AddWithValue("@nereye", nereye);
                        seferKomutu.Parameters.AddWithValue("@kalkis", TarihYaz(kalkis));
                        seferKomutu.Parameters.AddWithValue("@sure", sure);
                        seferKomutu.Parameters.AddWithValue("@fiyat", (double)fiyat);
                        seferKomutu.Parameters.AddWithValue("@koltuk", koltukSayisi);
                        int seferId = Convert.ToInt32(seferKomutu.ExecuteScalar());

                        // Rastgele satılmış koltuklar (1 numaralı koltuk demo kullanıcı için boş bırakılır)
                        int satilacak = oneCikanMi ? rastgele.Next(10, 18) : rastgele.Next(4, 12);
                        var koltuklar = Enumerable.Range(2, koltukSayisi - 1)
                                                  .OrderBy(_ => rastgele.Next())
                                                  .Take(satilacak);

                        foreach (int koltukNo in koltuklar)
                        {
                            DateTime satisTarihi = kalkis.AddDays(-rastgele.Next(1, 8));
                            if (satisTarihi > DateTime.Now)
                                satisTarihi = DateTime.Now;
                            OrnekBiletEkle(biletKomutu, ornekId, seferId, koltukNo, fiyat, satisTarihi);
                        }

                        // Demo kullanıcının "Biletlerim" sayfası boş görünmesin
                        if (!demoBiletiVar && kalkis > DateTime.Now.AddHours(12))
                        {
                            OrnekBiletEkle(biletKomutu, demoId, seferId, 1, fiyat, DateTime.Now);
                            demoBiletiVar = true;
                        }
                    }
                }
            }
        }

        islem.Commit();
    }

    private static void OrnekBiletEkle(SqliteCommand komut, int kullaniciId, int seferId, int koltukNo, decimal fiyat, DateTime tarih)
    {
        komut.Parameters.Clear();
        komut.Parameters.AddWithValue("@kullanici", kullaniciId);
        komut.Parameters.AddWithValue("@sefer", seferId);
        komut.Parameters.AddWithValue("@koltuk", koltukNo);
        komut.Parameters.AddWithValue("@tarih", TarihYaz(tarih));
        komut.Parameters.AddWithValue("@fiyat", (double)fiyat);
        komut.ExecuteNonQuery();
    }

    // ----------------------------------------------------------------
    // Kullanıcı işlemleri
    // ----------------------------------------------------------------

    // E-posta ve şifre doğruysa kullanıcıyı döndürür, değilse null.
    public static Kullanici GirisYap(string email, string sifre)
    {
        using var baglanti = BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = "SELECT Id, AdSoyad, Email, SifreHash, Rol FROM Kullanicilar WHERE Email = @email";
        komut.Parameters.AddWithValue("@email", email.Trim().ToLowerInvariant());

        using var okuyucu = komut.ExecuteReader();
        if (!okuyucu.Read())
            return null;

        var kullanici = new Kullanici
        {
            Id = okuyucu.GetInt32(0),
            AdSoyad = okuyucu.GetString(1),
            Email = okuyucu.GetString(2),
            SifreHash = okuyucu.GetString(3),
            Rol = okuyucu.GetString(4)
        };

        return SifreYardimcisi.Dogrula(sifre, kullanici.SifreHash) ? kullanici : null;
    }

    public static bool EmailKayitliMi(string email)
    {
        using var baglanti = BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = "SELECT COUNT(*) FROM Kullanicilar WHERE Email = @email";
        komut.Parameters.AddWithValue("@email", email.Trim().ToLowerInvariant());
        return (long)komut.ExecuteScalar() > 0;
    }

    public static void KullaniciEkle(string adSoyad, string email, string sifre)
    {
        using var baglanti = BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = "INSERT INTO Kullanicilar (AdSoyad, Email, SifreHash, Rol) VALUES (@ad, @email, @hash, 'Kullanici')";
        komut.Parameters.AddWithValue("@ad", adSoyad.Trim());
        komut.Parameters.AddWithValue("@email", email.Trim().ToLowerInvariant());
        komut.Parameters.AddWithValue("@hash", SifreYardimcisi.Hashle(sifre));
        komut.ExecuteNonQuery();
    }

    // ----------------------------------------------------------------
    // Firma işlemleri
    // ----------------------------------------------------------------

    public static List<Firma> FirmalariGetir()
    {
        var liste = new List<Firma>();
        using var baglanti = BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = @"SELECT f.Id, f.FirmaAdi, (SELECT COUNT(*) FROM Seferler s WHERE s.FirmaId = f.Id)
                              FROM Firmalar f ORDER BY f.FirmaAdi";

        using var okuyucu = komut.ExecuteReader();
        while (okuyucu.Read())
        {
            liste.Add(new Firma
            {
                Id = okuyucu.GetInt32(0),
                FirmaAdi = okuyucu.GetString(1),
                SeferSayisi = okuyucu.GetInt32(2)
            });
        }
        return liste;
    }

    public static void FirmaEkle(string firmaAdi)
    {
        using var baglanti = BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = "INSERT INTO Firmalar (FirmaAdi) VALUES (@ad)";
        komut.Parameters.AddWithValue("@ad", firmaAdi.Trim());
        komut.ExecuteNonQuery();
    }

    public static void FirmaGuncelle(int id, string firmaAdi)
    {
        using var baglanti = BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = "UPDATE Firmalar SET FirmaAdi = @ad WHERE Id = @id";
        komut.Parameters.AddWithValue("@ad", firmaAdi.Trim());
        komut.Parameters.AddWithValue("@id", id);
        komut.ExecuteNonQuery();
    }

    // ----------------------------------------------------------------
    // Sefer işlemleri
    // ----------------------------------------------------------------

    // Sefer sorgularının ortak kısmı (satılan koltuk sayısı da hesaplanır)
    private const string SeferSorgusu = @"
        SELECT s.Id, s.FirmaId, f.FirmaAdi, s.Nereden, s.Nereye, s.KalkisZamani,
               s.SureDakika, s.Fiyat, s.KoltukSayisi,
               (SELECT COUNT(*) FROM Biletler b WHERE b.SeferId = s.Id) AS Satilan
        FROM Seferler s
        JOIN Firmalar f ON f.Id = s.FirmaId ";

    private static Sefer SeferOku(SqliteDataReader okuyucu)
    {
        return new Sefer
        {
            Id = okuyucu.GetInt32(0),
            FirmaId = okuyucu.GetInt32(1),
            FirmaAdi = okuyucu.GetString(2),
            Nereden = okuyucu.GetString(3),
            Nereye = okuyucu.GetString(4),
            KalkisZamani = TarihOku(okuyucu.GetString(5)),
            SureDakika = okuyucu.GetInt32(6),
            Fiyat = Convert.ToDecimal(okuyucu.GetDouble(7)),
            KoltukSayisi = okuyucu.GetInt32(8),
            SatilanKoltuk = okuyucu.GetInt32(9)
        };
    }

    // Seçilen tarihteki ve henüz kalkmamış seferleri getirir.
    public static List<Sefer> SeferAra(string nereden, string nereye, DateTime tarih)
    {
        var liste = new List<Sefer>();
        using var baglanti = BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = SeferSorgusu + @"
            WHERE s.Nereden = @nereden AND s.Nereye = @nereye
              AND s.KalkisZamani >= @baslangic AND s.KalkisZamani < @bitis
              AND s.KalkisZamani > @simdi
            ORDER BY s.KalkisZamani";
        komut.Parameters.AddWithValue("@nereden", nereden);
        komut.Parameters.AddWithValue("@nereye", nereye);
        komut.Parameters.AddWithValue("@baslangic", TarihYaz(tarih.Date));
        komut.Parameters.AddWithValue("@bitis", TarihYaz(tarih.Date.AddDays(1)));
        komut.Parameters.AddWithValue("@simdi", TarihYaz(DateTime.Now));

        using var okuyucu = komut.ExecuteReader();
        while (okuyucu.Read())
            liste.Add(SeferOku(okuyucu));
        return liste;
    }

    public static List<Sefer> TumSeferleriGetir()
    {
        var liste = new List<Sefer>();
        using var baglanti = BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = SeferSorgusu + " ORDER BY s.KalkisZamani";

        using var okuyucu = komut.ExecuteReader();
        while (okuyucu.Read())
            liste.Add(SeferOku(okuyucu));
        return liste;
    }

    public static void SeferEkle(Sefer sefer)
    {
        using var baglanti = BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = @"INSERT INTO Seferler (FirmaId, Nereden, Nereye, KalkisZamani, SureDakika, Fiyat, KoltukSayisi)
                              VALUES (@firma, @nereden, @nereye, @kalkis, @sure, @fiyat, @koltuk)";
        SeferParametreleriEkle(komut, sefer);
        komut.ExecuteNonQuery();
    }

    public static void SeferGuncelle(Sefer sefer)
    {
        using var baglanti = BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = @"UPDATE Seferler SET FirmaId = @firma, Nereden = @nereden, Nereye = @nereye,
                                     KalkisZamani = @kalkis, SureDakika = @sure, Fiyat = @fiyat, KoltukSayisi = @koltuk
                              WHERE Id = @id";
        SeferParametreleriEkle(komut, sefer);
        komut.Parameters.AddWithValue("@id", sefer.Id);
        komut.ExecuteNonQuery();
    }

    private static void SeferParametreleriEkle(SqliteCommand komut, Sefer sefer)
    {
        komut.Parameters.AddWithValue("@firma", sefer.FirmaId);
        komut.Parameters.AddWithValue("@nereden", sefer.Nereden);
        komut.Parameters.AddWithValue("@nereye", sefer.Nereye);
        komut.Parameters.AddWithValue("@kalkis", TarihYaz(sefer.KalkisZamani));
        komut.Parameters.AddWithValue("@sure", sefer.SureDakika);
        komut.Parameters.AddWithValue("@fiyat", (double)sefer.Fiyat);
        komut.Parameters.AddWithValue("@koltuk", sefer.KoltukSayisi);
    }

    // Bilet satılmış seferler silinmez. Silindiyse true döner.
    public static bool SeferSil(int seferId)
    {
        using var baglanti = BaglantiAc();

        using (var kontrol = baglanti.CreateCommand())
        {
            kontrol.CommandText = "SELECT COUNT(*) FROM Biletler WHERE SeferId = @id";
            kontrol.Parameters.AddWithValue("@id", seferId);
            if ((long)kontrol.ExecuteScalar() > 0)
                return false;
        }

        using var komut = baglanti.CreateCommand();
        komut.CommandText = "DELETE FROM Seferler WHERE Id = @id";
        komut.Parameters.AddWithValue("@id", seferId);
        komut.ExecuteNonQuery();
        return true;
    }

    // Seferde satılmış en büyük koltuk numarası (koltuk sayısı bunun altına düşürülemez)
    public static int EnBuyukSatilanKoltuk(int seferId)
    {
        using var baglanti = BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = "SELECT IFNULL(MAX(KoltukNo), 0) FROM Biletler WHERE SeferId = @id";
        komut.Parameters.AddWithValue("@id", seferId);
        return Convert.ToInt32(komut.ExecuteScalar());
    }

    // ----------------------------------------------------------------
    // Bilet işlemleri
    // ----------------------------------------------------------------

    public static List<int> DoluKoltuklariGetir(int seferId)
    {
        var liste = new List<int>();
        using var baglanti = BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = "SELECT KoltukNo FROM Biletler WHERE SeferId = @id";
        komut.Parameters.AddWithValue("@id", seferId);

        using var okuyucu = komut.ExecuteReader();
        while (okuyucu.Read())
            liste.Add(okuyucu.GetInt32(0));
        return liste;
    }

    // Seçilen koltuklar için bilet oluşturur.
    // Başarılıysa null, hata varsa kullanıcıya gösterilecek mesajı döndürür.
    public static string BiletAl(int kullaniciId, int seferId, List<int> koltuklar)
    {
        using var baglanti = BaglantiAc();
        using var islem = baglanti.BeginTransaction();

        try
        {
            // Güncel sefer bilgisini veritabanından al
            decimal fiyat;
            int koltukSayisi;
            using (var seferKomutu = baglanti.CreateCommand())
            {
                seferKomutu.Transaction = islem;
                seferKomutu.CommandText = "SELECT Fiyat, KoltukSayisi FROM Seferler WHERE Id = @id";
                seferKomutu.Parameters.AddWithValue("@id", seferId);
                using var okuyucu = seferKomutu.ExecuteReader();
                if (!okuyucu.Read())
                    return "Sefer bulunamadı. Silinmiş olabilir.";
                fiyat = Convert.ToDecimal(okuyucu.GetDouble(0));
                koltukSayisi = okuyucu.GetInt32(1);
            }

            foreach (int koltukNo in koltuklar)
            {
                if (koltukNo < 1 || koltukNo > koltukSayisi)
                    return $"{koltukNo} numaralı koltuk bu otobüste bulunmuyor.";

                using var kontrol = baglanti.CreateCommand();
                kontrol.Transaction = islem;
                kontrol.CommandText = "SELECT COUNT(*) FROM Biletler WHERE SeferId = @sefer AND KoltukNo = @koltuk";
                kontrol.Parameters.AddWithValue("@sefer", seferId);
                kontrol.Parameters.AddWithValue("@koltuk", koltukNo);
                if ((long)kontrol.ExecuteScalar() > 0)
                    return $"{koltukNo} numaralı koltuk az önce başka bir yolcu tarafından satın alındı.";

                using var ekle = baglanti.CreateCommand();
                ekle.Transaction = islem;
                ekle.CommandText = @"INSERT INTO Biletler (KullaniciId, SeferId, KoltukNo, SatinAlmaTarihi, Fiyat)
                                     VALUES (@kullanici, @sefer, @koltuk, @tarih, @fiyat)";
                ekle.Parameters.AddWithValue("@kullanici", kullaniciId);
                ekle.Parameters.AddWithValue("@sefer", seferId);
                ekle.Parameters.AddWithValue("@koltuk", koltukNo);
                ekle.Parameters.AddWithValue("@tarih", TarihYaz(DateTime.Now));
                ekle.Parameters.AddWithValue("@fiyat", (double)fiyat);
                ekle.ExecuteNonQuery();
            }

            islem.Commit();
            return null;
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19) // UNIQUE kısıtı
        {
            return "Seçtiğiniz koltuklardan biri dolu. Lütfen tekrar seçin.";
        }
    }

    // Bileti siler; böylece koltuk tekrar boş hale gelir.
    public static void BiletIptal(int biletId, int kullaniciId)
    {
        using var baglanti = BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = "DELETE FROM Biletler WHERE Id = @id AND KullaniciId = @kullanici";
        komut.Parameters.AddWithValue("@id", biletId);
        komut.Parameters.AddWithValue("@kullanici", kullaniciId);
        komut.ExecuteNonQuery();
    }

    public static List<Bilet> KullaniciBiletleriniGetir(int kullaniciId) => BiletleriGetir(kullaniciId);

    public static List<Bilet> TumBiletleriGetir() => BiletleriGetir(null);

    // kullaniciId null ise tüm biletler getirilir.
    private static List<Bilet> BiletleriGetir(int? kullaniciId)
    {
        var liste = new List<Bilet>();
        using var baglanti = BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = @"
            SELECT b.Id, b.KullaniciId, b.SeferId, b.KoltukNo, b.SatinAlmaTarihi, b.Fiyat,
                   u.AdSoyad, u.Email, f.FirmaAdi, s.Nereden, s.Nereye, s.KalkisZamani
            FROM Biletler b
            JOIN Kullanicilar u ON u.Id = b.KullaniciId
            JOIN Seferler s     ON s.Id = b.SeferId
            JOIN Firmalar f     ON f.Id = s.FirmaId
            WHERE (@kullanici IS NULL OR b.KullaniciId = @kullanici)
            ORDER BY b.SatinAlmaTarihi DESC, b.Id DESC";
        komut.Parameters.AddWithValue("@kullanici", kullaniciId.HasValue ? kullaniciId.Value : DBNull.Value);

        using var okuyucu = komut.ExecuteReader();
        while (okuyucu.Read())
        {
            liste.Add(new Bilet
            {
                Id = okuyucu.GetInt32(0),
                KullaniciId = okuyucu.GetInt32(1),
                SeferId = okuyucu.GetInt32(2),
                KoltukNo = okuyucu.GetInt32(3),
                SatinAlmaTarihi = TarihOku(okuyucu.GetString(4)),
                Fiyat = Convert.ToDecimal(okuyucu.GetDouble(5)),
                YolcuAdi = okuyucu.GetString(6),
                YolcuEmail = okuyucu.GetString(7),
                FirmaAdi = okuyucu.GetString(8),
                Nereden = okuyucu.GetString(9),
                Nereye = okuyucu.GetString(10),
                KalkisZamani = TarihOku(okuyucu.GetString(11))
            });
        }
        return liste;
    }

    // ----------------------------------------------------------------
    // İstatistikler (Admin paneli)
    // ----------------------------------------------------------------

    public static SatisOzeti SatisOzetiGetir()
    {
        var ozet = new SatisOzeti();
        using var baglanti = BaglantiAc();

        using (var komut = baglanti.CreateCommand())
        {
            komut.CommandText = "SELECT COUNT(*), IFNULL(SUM(Fiyat), 0) FROM Biletler";
            using var okuyucu = komut.ExecuteReader();
            okuyucu.Read();
            ozet.BiletSayisi = okuyucu.GetInt32(0);
            ozet.ToplamTutar = Convert.ToDecimal(okuyucu.GetDouble(1));
        }

        using (var komut = baglanti.CreateCommand())
        {
            komut.CommandText = "SELECT IFNULL(SUM(KoltukSayisi), 0) FROM Seferler";
            ozet.ToplamKoltuk = Convert.ToInt32(komut.ExecuteScalar());
        }

        using (var komut = baglanti.CreateCommand())
        {
            komut.CommandText = "SELECT COUNT(*) FROM Seferler WHERE KalkisZamani > @simdi";
            komut.Parameters.AddWithValue("@simdi", TarihYaz(DateTime.Now));
            ozet.AktifSeferSayisi = Convert.ToInt32(komut.ExecuteScalar());
        }

        return ozet;
    }

    // Firma bazında satılan bilet sayısı ve toplam tutar
    public static List<(string FirmaAdi, int BiletSayisi, decimal Tutar)> FirmaSatislariniGetir()
    {
        var liste = new List<(string, int, decimal)>();
        using var baglanti = BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = @"
            SELECT f.FirmaAdi, COUNT(b.Id), IFNULL(SUM(b.Fiyat), 0)
            FROM Firmalar f
            LEFT JOIN Seferler s ON s.FirmaId = f.Id
            LEFT JOIN Biletler b ON b.SeferId = s.Id
            GROUP BY f.Id, f.FirmaAdi
            ORDER BY 3 DESC";

        using var okuyucu = komut.ExecuteReader();
        while (okuyucu.Read())
            liste.Add((okuyucu.GetString(0), okuyucu.GetInt32(1), Convert.ToDecimal(okuyucu.GetDouble(2))));
        return liste;
    }
}
