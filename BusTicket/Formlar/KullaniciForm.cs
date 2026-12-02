using BusTicket.Arayuz;
using BusTicket.Modeller;
using BusTicket.Veri;

namespace BusTicket.Formlar;

// Yolcu paneli: sefer arama ve biletlerim sayfaları
public class KullaniciForm : Form
{
    private readonly Kullanici kullanici;

    private Panel aramaSayfasi, biletSayfasi;

    // Arama sayfası kontrolleri
    private ComboBox cmbNereden, cmbNereye, cmbSiralama;
    private DateTimePicker dtpTarih;
    private Label lblSonucBaslik;
    private FlowLayoutPanel sonucListesi;

    // Biletlerim sayfası kontrolleri
    private DataGridView tabloBiletler;
    private Label lblBiletOzet;

    public KullaniciForm(Kullanici kullanici)
    {
        this.kullanici = kullanici;

        Text = "BusTicket - Yolcu Paneli";
        ClientSize = new Size(1180, 740);
        MinimumSize = new Size(1150, 640);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Tema.Arkaplan;
        Font = Tema.Yazi(10);

        aramaSayfasi = AramaSayfasiOlustur();
        biletSayfasi = BiletSayfasiOlustur();

        var menu = new UstMenu(kullanici.AdSoyad, "Yolcu", "Sefer Ara", "Biletlerim");
        menu.MenuSecildi += (s, sira) => SayfaGoster(sira);
        menu.CikisTiklandi += (s, e) => Close();

        // Dock sırası: önce Fill olan sayfalar, en son üst menü eklenir
        Controls.Add(aramaSayfasi);
        Controls.Add(biletSayfasi);
        Controls.Add(menu);

        Load += (s, e) =>
        {
            menu.Sec(0);
            SeferleriAra();
        };
    }

    private void SayfaGoster(int sira)
    {
        aramaSayfasi.Visible = sira == 0;
        biletSayfasi.Visible = sira == 1;
        if (sira == 1)
            BiletleriYukle();
    }

    // ------------------------------------------------------------
    // Sefer Ara sayfası
    // ------------------------------------------------------------

    private Panel AramaSayfasiOlustur()
    {
        var sayfa = new Panel { Dock = DockStyle.Fill, Padding = new Padding(28, 20, 28, 12), BackColor = Tema.Arkaplan };

        // Arama kartı
        var aramaKarti = new KartPanel { Dock = DockStyle.Top, Height = 104 };

        aramaKarti.Controls.Add(Tema.AlanBasligi("NEREDEN", 24, 18));
        cmbNereden = Tema.SecimKutusu(24, 44, 190);
        cmbNereden.Items.AddRange(Sefer.Sehirler);
        cmbNereden.SelectedItem = "İstanbul";
        aramaKarti.Controls.Add(cmbNereden);

        var btnDegistir = Tema.IkincilButon("⇄");
        btnDegistir.Font = Tema.Yazi(13, FontStyle.Bold);
        btnDegistir.Location = new Point(222, 41);
        btnDegistir.Size = new Size(42, 36);
        btnDegistir.Click += (s, e) =>
        {
            object gecici = cmbNereden.SelectedItem;
            cmbNereden.SelectedItem = cmbNereye.SelectedItem;
            cmbNereye.SelectedItem = gecici;
        };
        aramaKarti.Controls.Add(btnDegistir);

        aramaKarti.Controls.Add(Tema.AlanBasligi("NEREYE", 272, 18));
        cmbNereye = Tema.SecimKutusu(272, 44, 190);
        cmbNereye.Items.AddRange(Sefer.Sehirler);
        cmbNereye.SelectedItem = "Ankara";
        aramaKarti.Controls.Add(cmbNereye);

        aramaKarti.Controls.Add(Tema.AlanBasligi("TARİH", 482, 18));
        dtpTarih = new DateTimePicker
        {
            Location = new Point(482, 44),
            Width = 230,
            Font = Tema.Yazi(11),
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "dd MMMM yyyy, dddd",
            // Sadece bu haftanın (Pazartesi–Pazar) kalan günleri seçilebilir
            MinDate = DateTime.Today,
            MaxDate = Veritabani.HaftaBitisi,
            Value = DateTime.Today
        };
        aramaKarti.Controls.Add(dtpTarih);
        aramaKarti.Controls.Add(Tema.Etiket(
            $"Bu hafta: {Veritabani.HaftaBaslangici:dd MMM} – {Veritabani.HaftaBitisi:dd MMM yyyy}",
            8.5f, FontStyle.Regular, Tema.YaziGri, 482, 76));

        aramaKarti.Controls.Add(Tema.AlanBasligi("SIRALAMA", 732, 18));
        cmbSiralama = Tema.SecimKutusu(732, 44, 170);
        cmbSiralama.Items.AddRange(new object[] { "Erken kalkış", "Geç kalkış", "Fiyat (artan)", "Fiyat (azalan)" });
        cmbSiralama.SelectedIndex = 0;
        cmbSiralama.SelectedIndexChanged += (s, e) => SeferleriAra();
        aramaKarti.Controls.Add(cmbSiralama);

        var btnAra = new ModernButon { Text = "Sefer Ara", Location = new Point(922, 38), Size = new Size(150, 44) };
        btnAra.Click += (s, e) => SeferleriAra();
        aramaKarti.Controls.Add(btnAra);

        // Sonuç başlığı
        var baslikAlani = new Panel { Dock = DockStyle.Top, Height = 52, BackColor = Tema.Arkaplan };
        lblSonucBaslik = Tema.Etiket("", 12, FontStyle.Bold, Tema.Lacivert, 2, 18);
        baslikAlani.Controls.Add(lblSonucBaslik);

        // Sefer kartlarının listelendiği alan
        sonucListesi = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Tema.Arkaplan
        };
        sonucListesi.Resize += (s, e) => KartGenislikleriniAyarla();

        // Dock sırası: önce Fill, sonra üstteki kontroller aşağıdan yukarıya
        sayfa.Controls.Add(sonucListesi);
        sayfa.Controls.Add(baslikAlani);
        sayfa.Controls.Add(aramaKarti);
        return sayfa;
    }

    private void SeferleriAra()
    {
        string nereden = cmbNereden.SelectedItem as string;
        string nereye = cmbNereye.SelectedItem as string;

        if (nereden == null || nereye == null)
        {
            MessageBox.Show("Lütfen kalkış ve varış şehirlerini seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (nereden == nereye)
        {
            MessageBox.Show("Kalkış ve varış şehri aynı olamaz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        List<Sefer> seferler;
        try
        {
            seferler = Veritabani.SeferAra(nereden, nereye, dtpTarih.Value);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Seferler getirilemedi:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        // Seçilen sıralamayı uygula
        switch (cmbSiralama.SelectedIndex)
        {
            case 1: seferler = seferler.OrderByDescending(s => s.KalkisZamani).ToList(); break;
            case 2: seferler = seferler.OrderBy(s => s.Fiyat).ToList(); break;
            case 3: seferler = seferler.OrderByDescending(s => s.Fiyat).ToList(); break;
            default: seferler = seferler.OrderBy(s => s.KalkisZamani).ToList(); break;
        }

        lblSonucBaslik.Text = $"{nereden} → {nereye}   ·   {dtpTarih.Value:dd MMMM yyyy dddd}   ·   {seferler.Count} sefer bulundu";

        // Eski kartları temizle
        sonucListesi.SuspendLayout();
        while (sonucListesi.Controls.Count > 0)
            sonucListesi.Controls[0].Dispose();

        if (seferler.Count == 0)
        {
            var bosKart = new KartPanel { Size = new Size(900, 110) };
            bosKart.Controls.Add(Tema.Etiket("Bu tarihte uygun sefer bulunamadı.", 13, FontStyle.Bold, Tema.YaziKoyu, 28, 26));
            bosKart.Controls.Add(Tema.Etiket("Farklı bir tarih veya güzergah deneyebilirsiniz.", 10, FontStyle.Regular, Tema.YaziGri, 30, 60));
            sonucListesi.Controls.Add(bosKart);
        }

        foreach (Sefer sefer in seferler)
        {
            var kart = new SeferKarti(sefer);
            kart.KoltukSecTiklandi += Kart_KoltukSecTiklandi;
            sonucListesi.Controls.Add(kart);
        }

        KartGenislikleriniAyarla();
        sonucListesi.ResumeLayout();
    }

    // Kartların genişliğini liste genişliğine eşitler
    private void KartGenislikleriniAyarla()
    {
        int genislik = sonucListesi.ClientSize.Width - 4;
        foreach (Control kart in sonucListesi.Controls)
            kart.Width = genislik;
    }

    private void Kart_KoltukSecTiklandi(object sender, EventArgs e)
    {
        var kart = (SeferKarti)sender;
        using var form = new KoltukSecForm(kullanici, kart.Sefer);
        if (form.ShowDialog(this) == DialogResult.OK)
            SeferleriAra(); // boş koltuk sayıları güncellensin
    }

    // ------------------------------------------------------------
    // Biletlerim sayfası
    // ------------------------------------------------------------

    private Panel BiletSayfasiOlustur()
    {
        var sayfa = new Panel { Dock = DockStyle.Fill, Padding = new Padding(28, 20, 28, 24), BackColor = Tema.Arkaplan, Visible = false };

        var kart = new KartPanel { Dock = DockStyle.Fill, Padding = new Padding(20, 84, 20, 76), Size = new Size(1120, 620) };
        kart.Controls.Add(Tema.Etiket("Biletlerim", 18, FontStyle.Bold, Tema.Lacivert, 20, 18));
        lblBiletOzet = Tema.Etiket("", 10, FontStyle.Regular, Tema.YaziGri, 22, 54);
        kart.Controls.Add(lblBiletOzet);

        tabloBiletler = new DataGridView { Dock = DockStyle.Fill };
        Tema.TabloStili(tabloBiletler);
        Tema.SutunlariEkle(tabloBiletler, "Bilet No", "Firma", "Güzergah", "Kalkış", "Koltuk", "Fiyat", "Satın Alma", "Durum");
        tabloBiletler.Columns[0].FillWeight = 60;
        tabloBiletler.Columns[4].FillWeight = 50;
        tabloBiletler.Columns[2].FillWeight = 150;
        kart.Controls.Add(tabloBiletler);

        var btnIptal = new ModernButon
        {
            Text = "Seçili Bileti İptal Et",
            AnaRenk = Tema.Kirmizi,
            Location = new Point(20, kart.Height - 60),
            Size = new Size(200, 42),
            Anchor = AnchorStyles.Left | AnchorStyles.Bottom
        };
        btnIptal.Click += BtnIptal_Click;
        kart.Controls.Add(btnIptal);

        kart.Controls.Add(new Label
        {
            Text = "Kalkış saati geçmemiş biletler iptal edilebilir. İptal edilen koltuk tekrar satışa açılır.",
            Font = Tema.Yazi(9),
            ForeColor = Tema.YaziGri,
            AutoSize = true,
            Location = new Point(236, kart.Height - 48),
            Anchor = AnchorStyles.Left | AnchorStyles.Bottom
        });

        sayfa.Controls.Add(kart);
        return sayfa;
    }

    private void BiletleriYukle()
    {
        try
        {
            List<Bilet> biletler = Veritabani.KullaniciBiletleriniGetir(kullanici.Id);
            tabloBiletler.Rows.Clear();

            int aktif = 0;
            foreach (Bilet b in biletler.OrderByDescending(b => b.KalkisZamani))
            {
                bool gecmis = b.KalkisZamani <= DateTime.Now;
                if (!gecmis) aktif++;

                int satir = tabloBiletler.Rows.Add(
                    b.Id, b.FirmaAdi, b.Guzergah, b.KalkisZamani.ToString("dd.MM.yyyy HH:mm"),
                    b.KoltukNo, Tema.Para(b.Fiyat), b.SatinAlmaTarihi.ToString("dd.MM.yyyy HH:mm"),
                    gecmis ? "Tamamlandı" : "Aktif");

                // Bilet nesnesini satıra bağla (iptal işleminde kullanılır)
                tabloBiletler.Rows[satir].Tag = b;
                tabloBiletler.Rows[satir].Cells[7].Style.ForeColor = gecmis ? Tema.YaziGri : Tema.Yesil;
            }

            lblBiletOzet.Text = biletler.Count == 0
                ? "Henüz biletiniz yok. 'Sefer Ara' sayfasından bilet alabilirsiniz."
                : $"Toplam {biletler.Count} bilet  ·  {aktif} aktif bilet";
        }
        catch (Exception ex)
        {
            MessageBox.Show("Biletler getirilemedi:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BtnIptal_Click(object sender, EventArgs e)
    {
        if (tabloBiletler.CurrentRow?.Tag is not Bilet bilet)
        {
            MessageBox.Show("Lütfen iptal etmek istediğiniz bileti seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (bilet.KalkisZamani <= DateTime.Now)
        {
            MessageBox.Show("Kalkış saati geçmiş biletler iptal edilemez.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var onay = MessageBox.Show(
            $"{bilet.Guzergah} ({bilet.KalkisZamani:dd.MM.yyyy HH:mm}) seferindeki {bilet.KoltukNo} numaralı koltuk biletiniz iptal edilsin mi?\n\n" +
            $"{Tema.Para(bilet.Fiyat)} iade edilecektir (simülasyon).",
            "Bilet İptali", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

        if (onay != DialogResult.Yes)
            return;

        try
        {
            Veritabani.BiletIptal(bilet.Id, kullanici.Id);
            MessageBox.Show("Biletiniz iptal edildi.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            BiletleriYukle();
        }
        catch (Exception ex)
        {
            MessageBox.Show("İptal sırasında hata oluştu:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
