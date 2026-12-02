using BusTicket.Arayuz;
using BusTicket.Modeller;
using BusTicket.Veri;
using Microsoft.Data.Sqlite;

namespace BusTicket.Formlar;

// Yönetici paneli: genel bakış, seferler, firmalar ve satılan biletler
public class AdminForm : Form
{
    private readonly List<Panel> sayfalar = new();

    // Genel bakış
    private Label lblCiro, lblBiletSayisi, lblDoluluk, lblAktifSefer;
    private DataGridView tabloFirmaSatislari;

    // Seferler
    private DataGridView tabloSeferler;
    private ComboBox cmbFirma, cmbNereden, cmbNereye;
    private DateTimePicker dtpTarih, dtpSaat;
    private NumericUpDown nudSure, nudFiyat, nudKoltuk;
    private Label lblSeciliSefer;
    private int seciliSeferId;          // 0 ise yeni sefer
    private bool tabloYukleniyor;

    // Firmalar
    private DataGridView tabloFirmalar;
    private TextBox txtFirmaAdi;
    private int seciliFirmaId;

    // Satılan biletler
    private DataGridView tabloBiletler;
    private Label lblBiletOzet;

    public AdminForm(Kullanici admin)
    {
        Text = "BusTicket - Yönetici Paneli";
        ClientSize = new Size(1240, 760);
        MinimumSize = new Size(1200, 680);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Tema.Arkaplan;
        Font = Tema.Yazi(10);

        sayfalar.Add(GenelBakisSayfasiOlustur());
        sayfalar.Add(SeferlerSayfasiOlustur());
        sayfalar.Add(FirmalarSayfasiOlustur());
        sayfalar.Add(BiletlerSayfasiOlustur());

        var menu = new UstMenu(admin.AdSoyad, "Yönetici", "Genel Bakış", "Seferler", "Firmalar", "Satılan Biletler");
        menu.MenuSecildi += (s, sira) => SayfaGoster(sira);
        menu.CikisTiklandi += (s, e) => Close();

        // Dock sırası: önce Fill olan sayfalar, en son üst menü
        foreach (Panel sayfa in sayfalar)
            Controls.Add(sayfa);
        Controls.Add(menu);

        Load += (s, e) => menu.Sec(0);
    }

    private void SayfaGoster(int sira)
    {
        for (int i = 0; i < sayfalar.Count; i++)
            sayfalar[i].Visible = i == sira;

        try
        {
            switch (sira)
            {
                case 0: GenelBakisYukle(); break;
                case 1: FirmaSecenekleriniYukle(); SeferleriYukle(); break;
                case 2: FirmalariYukle(); break;
                case 3: BiletleriYukle(); break;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show("Veriler yüklenirken hata oluştu:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static Panel SayfaOlustur()
    {
        return new Panel { Dock = DockStyle.Fill, Padding = new Padding(28, 20, 28, 24), BackColor = Tema.Arkaplan, Visible = false };
    }

    // Başlığı ve içinde tablo bulunan kart
    private static KartPanel TabloKartiOlustur(string baslik, string aciklama, DataGridView tablo, out Label aciklamaEtiketi)
    {
        var kart = new KartPanel { Dock = DockStyle.Fill, Padding = new Padding(18, 78, 18, 18) };
        kart.Controls.Add(Tema.Etiket(baslik, 15, FontStyle.Bold, Tema.Lacivert, 18, 16));
        aciklamaEtiketi = Tema.Etiket(aciklama, 9.5f, FontStyle.Regular, Tema.YaziGri, 20, 48);
        kart.Controls.Add(aciklamaEtiketi);

        tablo.Dock = DockStyle.Fill;
        Tema.TabloStili(tablo);
        kart.Controls.Add(tablo);
        return kart;
    }

    // ------------------------------------------------------------
    // Genel Bakış
    // ------------------------------------------------------------

    private Panel GenelBakisSayfasiOlustur()
    {
        var sayfa = SayfaOlustur();

        // İstatistik kartlarını yan yana dizmek için tablo düzeni
        var kartlar = new TableLayoutPanel { Dock = DockStyle.Top, Height = 140, ColumnCount = 4, RowCount = 1, BackColor = Tema.Arkaplan };
        for (int i = 0; i < 4; i++)
            kartlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

        kartlar.Controls.Add(IstatistikKarti("TOPLAM SATIŞ TUTARI", "Satılan tüm biletler", out lblCiro), 0, 0);
        kartlar.Controls.Add(IstatistikKarti("SATILAN BİLET", "Aktif ve geçmiş biletler", out lblBiletSayisi), 1, 0);
        kartlar.Controls.Add(IstatistikKarti("DOLULUK ORANI", "Tüm seferlerdeki koltuklar", out lblDoluluk), 2, 0);
        kartlar.Controls.Add(IstatistikKarti("YAKLAŞAN SEFER", "Henüz kalkmamış seferler", out lblAktifSefer), 3, 0);

        var bosluk = new Panel { Dock = DockStyle.Top, Height = 8, BackColor = Tema.Arkaplan };

        tabloFirmaSatislari = new DataGridView();
        var tabloKarti = TabloKartiOlustur("Firma Bazlı Satışlar", "Her firmanın sattığı bilet sayısı ve toplam satış tutarı", tabloFirmaSatislari, out _);
        Tema.SutunlariEkle(tabloFirmaSatislari, "Firma", "Satılan Bilet", "Satış Tutarı", "Pay");

        // Dock sırası: önce Fill, sonra üstteki kontroller aşağıdan yukarıya
        sayfa.Controls.Add(tabloKarti);
        sayfa.Controls.Add(bosluk);
        sayfa.Controls.Add(kartlar);
        return sayfa;
    }

    private static KartPanel IstatistikKarti(string baslik, string aciklama, out Label degerEtiketi)
    {
        var kart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 16, 12) };
        kart.Controls.Add(Tema.AlanBasligi(baslik, 20, 18));
        degerEtiketi = Tema.Etiket("-", 22, FontStyle.Bold, Tema.Lacivert, 18, 42);
        kart.Controls.Add(degerEtiketi);
        kart.Controls.Add(Tema.Etiket(aciklama, 9, FontStyle.Regular, Tema.YaziGri, 20, 90));
        return kart;
    }

    private void GenelBakisYukle()
    {
        SatisOzeti ozet = Veritabani.SatisOzetiGetir();
        lblCiro.Text = Tema.Para(ozet.ToplamTutar);
        lblBiletSayisi.Text = ozet.BiletSayisi.ToString("N0");
        lblDoluluk.Text = $"%{ozet.DolulukOrani:0.0}";
        lblAktifSefer.Text = ozet.AktifSeferSayisi.ToString("N0");

        tabloFirmaSatislari.Rows.Clear();
        foreach (var (firmaAdi, biletSayisi, tutar) in Veritabani.FirmaSatislariniGetir())
        {
            double pay = ozet.ToplamTutar == 0 ? 0 : (double)(tutar / ozet.ToplamTutar) * 100;
            tabloFirmaSatislari.Rows.Add(firmaAdi, biletSayisi.ToString("N0"), Tema.Para(tutar), $"%{pay:0.0}");
        }
    }

    // ------------------------------------------------------------
    // Seferler
    // ------------------------------------------------------------

    private Panel SeferlerSayfasiOlustur()
    {
        var sayfa = SayfaOlustur();

        tabloSeferler = new DataGridView();
        var listeKarti = TabloKartiOlustur("Seferler", "Düzenlemek için listeden bir sefer seçin.", tabloSeferler, out _);
        Tema.SutunlariEkle(tabloSeferler, "No", "Firma", "Nereden", "Nereye", "Kalkış", "Süre", "Fiyat", "Koltuk", "Satılan", "Doluluk");
        // Sütun genişlik oranları
        int[] oranlar = { 45, 120, 85, 85, 130, 70, 80, 80, 85, 85 };
        for (int i = 0; i < oranlar.Length; i++)
            tabloSeferler.Columns[i].FillWeight = oranlar[i];
        // Firma ve kalkış sütunları içeriğe göre genişlesin
        tabloSeferler.Columns[1].AutoSizeMode = DataGridViewAutoSizeColumnMode.DisplayedCells;
        tabloSeferler.Columns[4].AutoSizeMode = DataGridViewAutoSizeColumnMode.DisplayedCells;
        tabloSeferler.SelectionChanged += TabloSeferler_SelectionChanged;

        var bosluk = new Panel { Dock = DockStyle.Right, Width = 16, BackColor = Tema.Arkaplan };

        // Sağdaki düzenleme formu
        var formKarti = new KartPanel { Dock = DockStyle.Right, Width = 340 };
        formKarti.Controls.Add(Tema.Etiket("Sefer Bilgileri", 15, FontStyle.Bold, Tema.Lacivert, 18, 16));
        lblSeciliSefer = Tema.Etiket("Yeni sefer", 9.5f, FontStyle.Regular, Tema.YaziGri, 20, 48);
        formKarti.Controls.Add(lblSeciliSefer);

        formKarti.Controls.Add(Tema.AlanBasligi("Firma", 20, 82));
        cmbFirma = Tema.SecimKutusu(20, 104, 300);
        formKarti.Controls.Add(cmbFirma);

        formKarti.Controls.Add(Tema.AlanBasligi("Nereden", 20, 144));
        cmbNereden = Tema.SecimKutusu(20, 166, 145);
        cmbNereden.Items.AddRange(Sefer.Sehirler);
        formKarti.Controls.Add(cmbNereden);

        formKarti.Controls.Add(Tema.AlanBasligi("Nereye", 175, 144));
        cmbNereye = Tema.SecimKutusu(175, 166, 145);
        cmbNereye.Items.AddRange(Sefer.Sehirler);
        formKarti.Controls.Add(cmbNereye);

        formKarti.Controls.Add(Tema.AlanBasligi("Tarih", 20, 206));
        dtpTarih = new DateTimePicker { Location = new Point(20, 228), Width = 145, Font = Tema.Yazi(11), Format = DateTimePickerFormat.Short };
        formKarti.Controls.Add(dtpTarih);

        formKarti.Controls.Add(Tema.AlanBasligi("Saat", 175, 206));
        dtpSaat = new DateTimePicker { Location = new Point(175, 228), Width = 145, Font = Tema.Yazi(11), Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm", ShowUpDown = true };
        formKarti.Controls.Add(dtpSaat);

        formKarti.Controls.Add(Tema.AlanBasligi("Süre (dakika)", 20, 268));
        nudSure = Tema.SayiKutusu(20, 290, 145, 30, 1800, 15, 360);
        formKarti.Controls.Add(nudSure);

        formKarti.Controls.Add(Tema.AlanBasligi("Fiyat (TL)", 175, 268));
        nudFiyat = Tema.SayiKutusu(175, 290, 145, 50, 20000, 25, 600);
        formKarti.Controls.Add(nudFiyat);

        formKarti.Controls.Add(Tema.AlanBasligi("Koltuk Sayısı (2+1)", 20, 330));
        nudKoltuk = Tema.SayiKutusu(20, 352, 145, 30, 45, 3, 36);
        formKarti.Controls.Add(nudKoltuk);

        var btnEkle = new ModernButon { Text = "Ekle", Location = new Point(20, 408), Size = new Size(145, 42) };
        btnEkle.Click += BtnSeferEkle_Click;
        var btnGuncelle = new ModernButon { Text = "Güncelle", AnaRenk = Tema.LacivertAcik, Location = new Point(175, 408), Size = new Size(145, 42) };
        btnGuncelle.Click += BtnSeferGuncelle_Click;
        var btnSil = new ModernButon { Text = "Sil", AnaRenk = Tema.Kirmizi, Location = new Point(20, 458), Size = new Size(145, 42) };
        btnSil.Click += BtnSeferSil_Click;
        var btnTemizle = Tema.IkincilButon("Temizle");
        btnTemizle.Location = new Point(175, 458);
        btnTemizle.Size = new Size(145, 42);
        btnTemizle.Click += (s, e) => SeferFormunuTemizle();
        formKarti.Controls.AddRange(new Control[] { btnEkle, btnGuncelle, btnSil, btnTemizle });

        formKarti.Controls.Add(new Label
        {
            Text = "Bileti satılmış seferler silinemez. Fiyat güncellemesi daha önce satılmış biletleri etkilemez.",
            Font = Tema.Yazi(8.5f),
            ForeColor = Tema.YaziGri,
            Location = new Point(20, 514),
            Size = new Size(300, 40)
        });

        // Dock sırası: önce Fill, sonra sağdaki kontroller içten dışa
        sayfa.Controls.Add(listeKarti);
        sayfa.Controls.Add(bosluk);
        sayfa.Controls.Add(formKarti);

        SeferFormunuTemizle();
        return sayfa;
    }

    private void FirmaSecenekleriniYukle()
    {
        cmbFirma.Items.Clear();
        foreach (Firma firma in Veritabani.FirmalariGetir())
            cmbFirma.Items.Add(firma);
    }

    private void SeferleriYukle()
    {
        tabloYukleniyor = true;
        tabloSeferler.Rows.Clear();

        foreach (Sefer s in Veritabani.TumSeferleriGetir())
        {
            int satir = tabloSeferler.Rows.Add(
                s.Id, s.FirmaAdi, s.Nereden, s.Nereye, s.KalkisZamani.ToString("dd.MM.yyyy HH:mm"),
                $"{s.SureDakika} dk", Tema.Para(s.Fiyat), s.KoltukSayisi, s.SatilanKoltuk, $"%{s.DolulukOrani:0}");
            tabloSeferler.Rows[satir].Tag = s;

            // Kalkmış seferleri soluk göster
            if (s.KalkisZamani <= DateTime.Now)
                tabloSeferler.Rows[satir].DefaultCellStyle.ForeColor = Tema.YaziGri;
        }

        tabloSeferler.ClearSelection();
        tabloYukleniyor = false;
        SeferFormunuTemizle();
    }

    private void TabloSeferler_SelectionChanged(object sender, EventArgs e)
    {
        if (tabloYukleniyor || tabloSeferler.SelectedRows.Count == 0)
            return;
        if (tabloSeferler.SelectedRows[0].Tag is not Sefer s)
            return;

        // Seçilen seferin bilgilerini forma doldur
        seciliSeferId = s.Id;
        lblSeciliSefer.Text = $"Seçili sefer: #{s.Id}";
        for (int i = 0; i < cmbFirma.Items.Count; i++)
        {
            if (((Firma)cmbFirma.Items[i]).Id == s.FirmaId)
                cmbFirma.SelectedIndex = i;
        }
        cmbNereden.SelectedItem = s.Nereden;
        cmbNereye.SelectedItem = s.Nereye;
        dtpTarih.Value = s.KalkisZamani.Date;
        dtpSaat.Value = s.KalkisZamani;
        nudSure.Value = Math.Clamp(s.SureDakika, (int)nudSure.Minimum, (int)nudSure.Maximum);
        nudFiyat.Value = Math.Clamp(s.Fiyat, nudFiyat.Minimum, nudFiyat.Maximum);
        nudKoltuk.Value = Math.Clamp(s.KoltukSayisi, (int)nudKoltuk.Minimum, (int)nudKoltuk.Maximum);
    }

    private void SeferFormunuTemizle()
    {
        seciliSeferId = 0;
        lblSeciliSefer.Text = "Yeni sefer";
        cmbFirma.SelectedIndex = cmbFirma.Items.Count > 0 ? 0 : -1;
        cmbNereden.SelectedItem = "İstanbul";
        cmbNereye.SelectedItem = "Ankara";
        dtpTarih.Value = DateTime.Today.AddDays(1);
        dtpSaat.Value = DateTime.Today.AddHours(9);
        nudSure.Value = 360;
        nudFiyat.Value = 600;
        nudKoltuk.Value = 36;
        tabloSeferler.ClearSelection();
    }

    // Formdaki bilgilerden Sefer nesnesi oluşturur. Hata varsa null döner.
    private Sefer FormdanSeferOku()
    {
        if (cmbFirma.SelectedItem is not Firma firma)
        {
            MessageBox.Show("Lütfen bir firma seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return null;
        }
        if (cmbNereden.SelectedItem == null || cmbNereye.SelectedItem == null)
        {
            MessageBox.Show("Lütfen kalkış ve varış şehirlerini seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return null;
        }
        if (cmbNereden.SelectedItem.Equals(cmbNereye.SelectedItem))
        {
            MessageBox.Show("Kalkış ve varış şehri aynı olamaz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return null;
        }

        DateTime saat = dtpSaat.Value;
        return new Sefer
        {
            Id = seciliSeferId,
            FirmaId = firma.Id,
            Nereden = (string)cmbNereden.SelectedItem,
            Nereye = (string)cmbNereye.SelectedItem,
            KalkisZamani = dtpTarih.Value.Date.AddHours(saat.Hour).AddMinutes(saat.Minute),
            SureDakika = (int)nudSure.Value,
            Fiyat = nudFiyat.Value,
            KoltukSayisi = (int)nudKoltuk.Value
        };
    }

    private void BtnSeferEkle_Click(object sender, EventArgs e)
    {
        Sefer sefer = FormdanSeferOku();
        if (sefer == null)
            return;

        if (sefer.KalkisZamani <= DateTime.Now)
        {
            MessageBox.Show("Yeni seferin kalkış zamanı ileri bir tarih olmalıdır.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (sefer.KalkisZamani.Date > Veritabani.HaftaBitisi)
        {
            MessageBox.Show($"Yolcular yalnızca bu haftanın seferlerini arayabilir. Lütfen en geç {Veritabani.HaftaBitisi:dd MMMM dddd} tarihini seçin.",
                "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            Veritabani.SeferEkle(sefer);
            MessageBox.Show("Sefer eklendi.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            SeferleriYukle();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Sefer eklenemedi:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BtnSeferGuncelle_Click(object sender, EventArgs e)
    {
        if (seciliSeferId == 0)
        {
            MessageBox.Show("Güncellemek için listeden bir sefer seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Sefer sefer = FormdanSeferOku();
        if (sefer == null)
            return;

        try
        {
            // Satılmış bir koltuk varsa koltuk sayısı onun altına düşürülemez
            int enBuyukKoltuk = Veritabani.EnBuyukSatilanKoltuk(sefer.Id);
            if (sefer.KoltukSayisi < enBuyukKoltuk)
            {
                MessageBox.Show($"Bu seferde {enBuyukKoltuk} numaralı koltuk satılmış. Koltuk sayısı {enBuyukKoltuk} değerinden az olamaz.",
                    "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Veritabani.SeferGuncelle(sefer);
            MessageBox.Show("Sefer güncellendi.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            SeferleriYukle();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Sefer güncellenemedi:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BtnSeferSil_Click(object sender, EventArgs e)
    {
        if (seciliSeferId == 0)
        {
            MessageBox.Show("Silmek için listeden bir sefer seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var onay = MessageBox.Show($"#{seciliSeferId} numaralı sefer silinsin mi?", "Sefer Sil", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (onay != DialogResult.Yes)
            return;

        try
        {
            if (!Veritabani.SeferSil(seciliSeferId))
            {
                MessageBox.Show("Bu sefere ait satılmış biletler olduğu için sefer silinemez.", "Silinemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            MessageBox.Show("Sefer silindi.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            SeferleriYukle();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Sefer silinemedi:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ------------------------------------------------------------
    // Firmalar
    // ------------------------------------------------------------

    private Panel FirmalarSayfasiOlustur()
    {
        var sayfa = SayfaOlustur();

        tabloFirmalar = new DataGridView();
        var listeKarti = TabloKartiOlustur("Firmalar", "Düzenlemek için listeden bir firma seçin.", tabloFirmalar, out _);
        Tema.SutunlariEkle(tabloFirmalar, "No", "Firma Adı", "Sefer Sayısı");
        tabloFirmalar.Columns[0].FillWeight = 40;
        tabloFirmalar.SelectionChanged += (s, e) =>
        {
            if (tabloFirmalar.SelectedRows.Count > 0 && tabloFirmalar.SelectedRows[0].Tag is Firma f)
            {
                seciliFirmaId = f.Id;
                txtFirmaAdi.Text = f.FirmaAdi;
            }
        };

        var bosluk = new Panel { Dock = DockStyle.Right, Width = 16, BackColor = Tema.Arkaplan };

        var formKarti = new KartPanel { Dock = DockStyle.Right, Width = 340 };
        formKarti.Controls.Add(Tema.Etiket("Firma Bilgileri", 15, FontStyle.Bold, Tema.Lacivert, 18, 16));
        formKarti.Controls.Add(Tema.AlanBasligi("Firma Adı", 20, 70));
        txtFirmaAdi = Tema.MetinKutusu(20, 92, 300);
        formKarti.Controls.Add(txtFirmaAdi);

        var btnEkle = new ModernButon { Text = "Ekle", Location = new Point(20, 142), Size = new Size(145, 42) };
        btnEkle.Click += BtnFirmaEkle_Click;
        var btnGuncelle = new ModernButon { Text = "Güncelle", AnaRenk = Tema.LacivertAcik, Location = new Point(175, 142), Size = new Size(145, 42) };
        btnGuncelle.Click += BtnFirmaGuncelle_Click;
        var btnTemizle = Tema.IkincilButon("Temizle");
        btnTemizle.Location = new Point(20, 192);
        btnTemizle.Size = new Size(300, 42);
        btnTemizle.Click += (s, e) => FirmaFormunuTemizle();
        formKarti.Controls.AddRange(new Control[] { btnEkle, btnGuncelle, btnTemizle });

        sayfa.Controls.Add(listeKarti);
        sayfa.Controls.Add(bosluk);
        sayfa.Controls.Add(formKarti);
        return sayfa;
    }

    private void FirmalariYukle()
    {
        tabloFirmalar.Rows.Clear();
        foreach (Firma f in Veritabani.FirmalariGetir())
        {
            int satir = tabloFirmalar.Rows.Add(f.Id, f.FirmaAdi, f.SeferSayisi);
            tabloFirmalar.Rows[satir].Tag = f;
        }
        FirmaFormunuTemizle();
    }

    private void FirmaFormunuTemizle()
    {
        seciliFirmaId = 0;
        txtFirmaAdi.Clear();
        tabloFirmalar.ClearSelection();
    }

    private bool FirmaAdiGecerliMi()
    {
        if (txtFirmaAdi.Text.Trim().Length < 2)
        {
            MessageBox.Show("Lütfen geçerli bir firma adı girin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
        return true;
    }

    private void BtnFirmaEkle_Click(object sender, EventArgs e)
    {
        if (!FirmaAdiGecerliMi())
            return;

        try
        {
            Veritabani.FirmaEkle(txtFirmaAdi.Text);
            MessageBox.Show("Firma eklendi.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            FirmalariYukle();
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            MessageBox.Show("Bu isimde bir firma zaten var.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Firma eklenemedi:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BtnFirmaGuncelle_Click(object sender, EventArgs e)
    {
        if (seciliFirmaId == 0)
        {
            MessageBox.Show("Güncellemek için listeden bir firma seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (!FirmaAdiGecerliMi())
            return;

        try
        {
            Veritabani.FirmaGuncelle(seciliFirmaId, txtFirmaAdi.Text);
            MessageBox.Show("Firma güncellendi.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            FirmalariYukle();
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            MessageBox.Show("Bu isimde bir firma zaten var.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Firma güncellenemedi:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ------------------------------------------------------------
    // Satılan Biletler
    // ------------------------------------------------------------

    private Panel BiletlerSayfasiOlustur()
    {
        var sayfa = SayfaOlustur();
        tabloBiletler = new DataGridView();
        var kart = TabloKartiOlustur("Satılan Biletler", "", tabloBiletler, out lblBiletOzet);
        Tema.SutunlariEkle(tabloBiletler, "Bilet No", "Yolcu", "E-posta", "Firma", "Güzergah", "Kalkış", "Koltuk", "Fiyat", "Satın Alma");
        tabloBiletler.Columns[0].FillWeight = 55;
        tabloBiletler.Columns[6].FillWeight = 50;
        tabloBiletler.Columns[4].FillWeight = 140;
        sayfa.Controls.Add(kart);
        return sayfa;
    }

    private void BiletleriYukle()
    {
        List<Bilet> biletler = Veritabani.TumBiletleriGetir();
        tabloBiletler.Rows.Clear();
        foreach (Bilet b in biletler)
        {
            tabloBiletler.Rows.Add(b.Id, b.YolcuAdi, b.YolcuEmail, b.FirmaAdi, b.Guzergah,
                b.KalkisZamani.ToString("dd.MM.yyyy HH:mm"), b.KoltukNo, Tema.Para(b.Fiyat),
                b.SatinAlmaTarihi.ToString("dd.MM.yyyy HH:mm"));
        }

        decimal toplam = biletler.Sum(b => b.Fiyat);
        lblBiletOzet.Text = $"{biletler.Count:N0} bilet  ·  Toplam {Tema.Para(toplam)}";
    }
}
