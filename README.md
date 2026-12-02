# BusTicket – Otobüs Bileti Satış Otomasyonu

C# ve Windows Forms ile geliştirilmiş, SQLite veritabanı kullanan masaüstü otobüs bileti satış uygulaması.
Bilişim Sistemleri Mühendisliği öğrenci portföy projesidir. Kod yapısı bilerek sade tutulmuştur.

## Özellikler

### Yolcu paneli
- Üye olma ve giriş yapma
- Kalkış / varış şehri ve tarihe göre sefer arama (11 şehir, yalnızca içinde bulunulan haftanın günleri seçilebilir)
- Firma, kalkış–varış saati, süre, fiyat ve boş koltuk bilgisiyle sefer listesi
- Kalkış saatine veya fiyata göre sıralama
- Gerçek otobüs düzenine benzeyen görsel **2+1 koltuk seçme ekranı**
  (boş, dolu ve seçili koltuklar farklı renklerde)
- Tek seferde en fazla 5 koltuk seçme
- Bilet satın alma simülasyonu (gerçek ödeme alınmaz)
- Kendi biletlerini görüntüleme ve kalkışı geçmemiş biletleri iptal etme

### Yönetici (admin) paneli
- Toplam satış tutarı, satılan bilet sayısı, doluluk oranı ve yaklaşan sefer sayısı
- Firma bazlı satış tablosu
- Sefer ekleme, güncelleme, silme ve fiyat belirleme
- Firma ekleme ve düzenleme
- Satılan tüm biletleri görüntüleme

### Veri güvenliği ve kurallar
- Şifreler düz metin olarak saklanmaz; .NET'in hazır **PBKDF2 (SHA-256, 100.000 iterasyon, rastgele tuz)** yöntemiyle hashlenir.
- Tüm SQL sorguları **parametreli** yazılmıştır.
- Aynı seferde aynı koltuk iki kez satılamaz (`UNIQUE(SeferId, KoltukNo)` + satın alma öncesi kontrol).
- Bilet iptal edildiğinde koltuk tekrar boş hale gelir.
- Bileti satılmış seferler silinemez (kod kontrolü + `ON DELETE RESTRICT`).
- Satılmış koltuk varsa seferin koltuk sayısı o koltuğun altına düşürülemez.

## Kullanılan teknolojiler

- C# / .NET 8
- Windows Forms
- SQLite (`Microsoft.Data.Sqlite`)

Ücretli arayüz kütüphanesi kullanılmamıştır; kartlar, butonlar ve koltuklar basit özel kontrollerle çizilmiştir.

## Proje yapısı

```
BusTicket/
├── Program.cs              Uygulamanın başlangıç noktası
├── Modeller/               Kullanici, Firma, Sefer, Bilet, SatisOzeti sınıfları
├── Veri/
│   ├── Veritabani.cs       Tüm veritabanı işlemleri (tablolar, örnek veriler, sorgular)
│   └── SifreYardimcisi.cs  Şifre hashleme ve doğrulama
├── Arayuz/                 Tema (renk/yazı), kart, buton, koltuk ve otobüs kontrolleri
└── Formlar/                GirisForm, KullaniciForm, KoltukSecForm, AdminForm
```

## Veritabanı

| Tablo | Alanlar |
|---|---|
| Kullanicilar | Id, AdSoyad, Email, SifreHash, Rol |
| Firmalar | Id, FirmaAdi |
| Seferler | Id, FirmaId, Nereden, Nereye, KalkisZamani, SureDakika, Fiyat, KoltukSayisi |
| Biletler | Id, KullaniciId, SeferId, KoltukNo, SatinAlmaTarihi, Fiyat |

Veritabanı dosyası (`busticket.db`) uygulamanın çalıştığı klasörde oluşturulur ve uygulama kapatıldığında silinmez.
İlk çalıştırmada örnek kullanıcılar ve firmalar eklenir. Ayrıca uygulama her açıldığında **içinde bulunulan haftanın
(Pazartesi–Pazar)** seferi olmayan günleri için tüm şehir çiftleri arasında günde 3 sefer ve örnek satışlar oluşturulur.
Böylece hangi hafta çalıştırılırsa çalıştırılsın her aramada sefer bulunur. Sefer süresi ve fiyatı şehirler arası
yaklaşık mesafeden hesaplanır. Örnek verilerde en yüksek ciroyu **Mert Turizm** yapar.

Örnek verileri yeniden oluşturmak için uygulama kapalıyken `busticket.db` dosyasını silmeniz yeterlidir.


## Demo hesaplar

| Rol | E-posta | Şifre |
|---|---|---|
| Yönetici | `admin@busticket.com` | `Admin123!` |
| Yolcu | `demo@busticket.com` | `Demo123!` |

> ⚠️ Bu hesaplar **yalnızca demo amaçlıdır** ve uygulama ilk çalıştırıldığında yerel veritabanına eklenir.
> Gerçek bir ortamda bu şifreler kullanılmamalı, yönetici hesabı güçlü bir şifreyle oluşturulmalıdır.
> Yeni yolcu hesabı giriş ekranındaki **Üye ol** bağlantısıyla oluşturulabilir.

