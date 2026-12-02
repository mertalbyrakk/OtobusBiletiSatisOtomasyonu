using BusTicket.Arayuz;
using BusTicket.Modeller;
using BusTicket.Veri;

namespace BusTicket.Formlar;

// 2+1 otobüs düzeninde koltuk seçme ve bilet satın alma ekranı
public class KoltukSecForm : Form
{
    private const int EnFazlaKoltuk = 5;
    private const int KoltukAraligi = 48;   // iki sıra arası yatay mesafe

    private readonly Kullanici kullanici;
    private readonly Sefer sefer;
    private readonly List<int> seciliKoltuklar = new();

    private OtobusPaneli otobus;
    private Label lblSecilenler, lblToplam;
    private ModernButon btnSatinAl;

    public KoltukSecForm(Kullanici kullanici, Sefer sefer)
    {
        this.kullanici = kullanici;
        this.sefer = sefer;

        int siraSayisi = (sefer.KoltukSayisi + 2) / 3;
        int otobusGenisligi = OtobusPaneli.OnBolumGenisligi + siraSayisi * KoltukAraligi + 20;
        int kartGenisligi = Math.Max(otobusGenisligi + 48, 780);

        Text = "Koltuk Seçimi";
        ClientSize = new Size(kartGenisligi + 48, 620);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Tema.Arkaplan;
        Font = Tema.Yazi(10);

        Controls.Add(BilgiKartiOlustur(kartGenisligi));
        Controls.Add(OtobusKartiOlustur(kartGenisligi, otobusGenisligi));
        Controls.Add(OzetKartiOlustur(kartGenisligi));

        KoltuklariYukle();
        OzetiGuncelle();
    }

    // Üstte sefer bilgilerini gösteren kart
    private KartPanel BilgiKartiOlustur(int genislik)
    {
        var kart = new KartPanel { Location = new Point(24, 20), Size = new Size(genislik, 92) };
        kart.Controls.Add(Tema.Etiket($"{sefer.Nereden}  →  {sefer.Nereye}", 16, FontStyle.Bold, Tema.Lacivert, 22, 16));
        kart.Controls.Add(Tema.Etiket(
            $"{sefer.FirmaAdi}   ·   {sefer.KalkisZamani:dd MMMM yyyy dddd, HH:mm}   ·   Varış {sefer.VarisZamani:HH:mm}   ·   2+1 Otobüs",
            10, FontStyle.Regular, Tema.YaziGri, 24, 54));

        kart.Controls.Add(Tema.Etiket(Tema.Para(sefer.Fiyat), 18, FontStyle.Bold, Tema.LacivertAcik, genislik - 170, 14));
        kart.Controls.Add(Tema.Etiket("koltuk başı", 9, FontStyle.Regular, Tema.YaziGri, genislik - 166, 56));
        return kart;
    }

    // Ortada otobüs planını gösteren kart
    private KartPanel OtobusKartiOlustur(int genislik, int otobusGenisligi)
    {
        var kart = new KartPanel { Location = new Point(24, 128), Size = new Size(genislik, 318) };
        kart.Controls.Add(Tema.Etiket("Koltuk Planı", 13, FontStyle.Bold, Tema.YaziKoyu, 22, 16));
        kart.Controls.Add(Tema.Etiket("Otobüsün önü solda", 9, FontStyle.Regular, Tema.YaziGri, 24, 44));

        // Renk açıklamaları (lejant)
        LejantEkle(kart, genislik - 330, 22, KoltukDurumu.Bos, "Boş");
        LejantEkle(kart, genislik - 230, 22, KoltukDurumu.Dolu, "Dolu");
        LejantEkle(kart, genislik - 130, 22, KoltukDurumu.Secili, "Seçili");

        otobus = new OtobusPaneli
        {
            Location = new Point((genislik - otobusGenisligi) / 2, 80),
            Size = new Size(otobusGenisligi, 214)
        };

        // Koltuk yerleşimi (2+1):
        //   üst sıra   : tekli koltuklar   (3, 6, 9 ...)
        //   koridor
        //   orta sıra  : koridor yanı      (2, 5, 8 ...)
        //   alt sıra   : cam kenarı        (1, 4, 7 ...)
        for (int no = 1; no <= sefer.KoltukSayisi; no++)
        {
            int sira = (no - 1) / 3;
            int konum = (no - 1) % 3;

            int x = OtobusPaneli.OnBolumGenisligi + sira * KoltukAraligi;
            int y = konum == 2 ? 16 : (konum == 1 ? 112 : 158);

            var koltuk = new KoltukKontrol(no) { Location = new Point(x, y) };
            koltuk.Click += Koltuk_Click;
            otobus.Controls.Add(koltuk);
        }

        kart.Controls.Add(otobus);
        return kart;
    }

    private static void LejantEkle(Control kart, int x, int y, KoltukDurumu durum, string metin)
    {
        // Küçük, tıklanamayan örnek koltuk
        var ornek = new KoltukKontrol(0) { Location = new Point(x, y), Size = new Size(28, 24), Durum = durum, Enabled = false };
        kart.Controls.Add(ornek);
        kart.Controls.Add(Tema.Etiket(metin, 9.5f, FontStyle.Regular, Tema.YaziKoyu, x + 34, y + 2));
    }

    // Altta seçilen koltukları ve toplam tutarı gösteren kart
    private KartPanel OzetKartiOlustur(int genislik)
    {
        var kart = new KartPanel { Location = new Point(24, 462), Size = new Size(genislik, 134) };

        kart.Controls.Add(Tema.AlanBasligi("SEÇİLEN KOLTUKLAR", 22, 18));
        lblSecilenler = Tema.Etiket("", 13, FontStyle.Bold, Tema.YaziKoyu, 22, 42);
        kart.Controls.Add(lblSecilenler);
        kart.Controls.Add(Tema.Etiket($"Tek seferde en fazla {EnFazlaKoltuk} koltuk seçebilirsiniz. Bu bir ödeme simülasyonudur, gerçek ödeme alınmaz.",
            8.5f, FontStyle.Regular, Tema.YaziGri, 22, 96));

        kart.Controls.Add(Tema.AlanBasligi("TOPLAM TUTAR", genislik - 400, 18));
        lblToplam = Tema.Etiket("", 18, FontStyle.Bold, Tema.Lacivert, genislik - 402, 38);
        kart.Controls.Add(lblToplam);

        btnSatinAl = new ModernButon { Text = "Satın Al", Location = new Point(genislik - 204, 28), Size = new Size(180, 48) };
        btnSatinAl.Click += BtnSatinAl_Click;
        kart.Controls.Add(btnSatinAl);

        return kart;
    }

    // Veritabanından dolu koltukları okuyup renklendirir
    private void KoltuklariYukle()
    {
        List<int> doluKoltuklar;
        try
        {
            doluKoltuklar = Veritabani.DoluKoltuklariGetir(sefer.Id);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Koltuk bilgileri alınamadı:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            doluKoltuklar = new List<int>();
        }

        seciliKoltuklar.Clear();
        foreach (KoltukKontrol koltuk in otobus.Controls)
            koltuk.Durum = doluKoltuklar.Contains(koltuk.KoltukNo) ? KoltukDurumu.Dolu : KoltukDurumu.Bos;
    }

    private void Koltuk_Click(object sender, EventArgs e)
    {
        var koltuk = (KoltukKontrol)sender;

        if (koltuk.Durum == KoltukDurumu.Dolu)
            return;

        if (koltuk.Durum == KoltukDurumu.Secili)
        {
            koltuk.Durum = KoltukDurumu.Bos;
            seciliKoltuklar.Remove(koltuk.KoltukNo);
        }
        else
        {
            if (seciliKoltuklar.Count >= EnFazlaKoltuk)
            {
                MessageBox.Show($"Tek seferde en fazla {EnFazlaKoltuk} koltuk seçebilirsiniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            koltuk.Durum = KoltukDurumu.Secili;
            seciliKoltuklar.Add(koltuk.KoltukNo);
        }

        OzetiGuncelle();
    }

    private void OzetiGuncelle()
    {
        seciliKoltuklar.Sort();

        lblSecilenler.Text = seciliKoltuklar.Count == 0
            ? "Henüz koltuk seçmediniz"
            : string.Join(", ", seciliKoltuklar) + " numaralı koltuk";

        lblToplam.Text = Tema.Para(sefer.Fiyat * seciliKoltuklar.Count);
        btnSatinAl.Enabled = seciliKoltuklar.Count > 0;
    }

    private void BtnSatinAl_Click(object sender, EventArgs e)
    {
        if (seciliKoltuklar.Count == 0)
            return;

        decimal toplam = sefer.Fiyat * seciliKoltuklar.Count;
        var onay = MessageBox.Show(
            $"Sefer: {sefer.Nereden} → {sefer.Nereye}\n" +
            $"Tarih: {sefer.KalkisZamani:dd MMMM yyyy, HH:mm}\n" +
            $"Koltuk: {string.Join(", ", seciliKoltuklar)}\n" +
            $"Toplam: {Tema.Para(toplam)}\n\n" +
            "Bu bir ödeme simülasyonudur, gerçek ödeme alınmaz.\nÖdemeyi onaylıyor musunuz?",
            "Ödeme Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

        if (onay != DialogResult.Yes)
            return;

        try
        {
            string hata = Veritabani.BiletAl(kullanici.Id, sefer.Id, seciliKoltuklar);
            if (hata != null)
            {
                MessageBox.Show(hata, "Satın Alınamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                KoltuklariYukle();
                OzetiGuncelle();
                return;
            }

            MessageBox.Show("Ödeme başarılı! Biletlerinizi 'Biletlerim' sayfasında görebilirsiniz.\nİyi yolculuklar dileriz.",
                "Bilet Satın Alındı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Satın alma sırasında hata oluştu:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
