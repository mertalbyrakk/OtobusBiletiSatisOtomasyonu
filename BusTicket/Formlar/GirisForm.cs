using BusTicket.Arayuz;
using BusTicket.Modeller;
using BusTicket.Veri;

namespace BusTicket.Formlar;

// Giriş ve üye olma ekranı
public class GirisForm : Form
{
    private KartPanel girisKarti;
    private KartPanel kayitKarti;

    private TextBox txtGirisEmail, txtGirisSifre;
    private TextBox txtAdSoyad, txtKayitEmail, txtKayitSifre, txtKayitSifreTekrar;
    private ModernButon btnGiris, btnKayit;

    public GirisForm()
    {
        Text = "BusTicket - Giriş";
        ClientSize = new Size(960, 580);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = Tema.Arkaplan;
        Font = Tema.Yazi(10);

        Controls.Add(SolPaneliOlustur());

        girisKarti = GirisKartiOlustur();
        kayitKarti = KayitKartiOlustur();
        kayitKarti.Visible = false;
        Controls.Add(girisKarti);
        Controls.Add(kayitKarti);

        AcceptButton = btnGiris;
    }

    // Sol taraftaki lacivert tanıtım alanı
    private Panel SolPaneliOlustur()
    {
        var panel = new Panel { Dock = DockStyle.Left, Width = 400, BackColor = Tema.Lacivert };
        var acikYazi = Color.FromArgb(190, 200, 225);

        panel.Controls.Add(new Logo { AcikRenk = true, Location = new Point(48, 52) });
        panel.Controls.Add(Tema.Etiket("Yolculuğunu\nkolayca planla.", 24, FontStyle.Bold, Color.White, 44, 140));
        panel.Controls.Add(Tema.Etiket("Seferleri ara, koltuğunu otobüs planı üzerinden\nseç ve biletini saniyeler içinde al.",
            10.5f, FontStyle.Regular, acikYazi, 48, 240));

        string[] ozellikler = { "Tarihe göre sefer arama", "Görsel 2+1 koltuk seçimi", "Biletlerini tek yerden yönet" };
        for (int i = 0; i < ozellikler.Length; i++)
        {
            panel.Controls.Add(Tema.Etiket("✓", 12, FontStyle.Bold, Color.FromArgb(130, 170, 255), 48, 320 + i * 38));
            panel.Controls.Add(Tema.Etiket(ozellikler[i], 11, FontStyle.Regular, Color.White, 74, 321 + i * 38));
        }

        panel.Controls.Add(Tema.Etiket("BusTicket · Öğrenci portföy projesi", 9, FontStyle.Regular, acikYazi, 48, 530));
        return panel;
    }

    private KartPanel GirisKartiOlustur()
    {
        var kart = new KartPanel { Location = new Point(480, 100), Size = new Size(400, 380) };

        kart.Controls.Add(Tema.Etiket("Giriş Yap", 20, FontStyle.Bold, Tema.Lacivert, 30, 26));
        kart.Controls.Add(Tema.Etiket("Hesabına giriş yaparak devam et.", 10, FontStyle.Regular, Tema.YaziGri, 33, 70));

        kart.Controls.Add(Tema.AlanBasligi("E-posta", 32, 112));
        txtGirisEmail = Tema.MetinKutusu(32, 135, 336);
        kart.Controls.Add(txtGirisEmail);

        kart.Controls.Add(Tema.AlanBasligi("Şifre", 32, 180));
        txtGirisSifre = Tema.MetinKutusu(32, 203, 336, sifre: true);
        kart.Controls.Add(txtGirisSifre);

        btnGiris = new ModernButon { Text = "Giriş Yap", Location = new Point(32, 258), Size = new Size(336, 44) };
        btnGiris.Click += BtnGiris_Click;
        kart.Controls.Add(btnGiris);

        var link = new LinkLabel
        {
            Text = "Hesabın yok mu? Üye ol",
            Location = new Point(32, 320),
            AutoSize = true,
            LinkColor = Tema.LacivertAcik,
            ActiveLinkColor = Tema.Lacivert,
            LinkBehavior = LinkBehavior.HoverUnderline,
            Font = Tema.Yazi(10)
        };
        link.LinkClicked += (s, e) => KartDegistir(kayitGoster: true);
        kart.Controls.Add(link);

        return kart;
    }

    private KartPanel KayitKartiOlustur()
    {
        var kart = new KartPanel { Location = new Point(480, 34), Size = new Size(400, 512) };

        kart.Controls.Add(Tema.Etiket("Üye Ol", 20, FontStyle.Bold, Tema.Lacivert, 30, 26));
        kart.Controls.Add(Tema.Etiket("Birkaç bilgiyle hemen hesap oluştur.", 10, FontStyle.Regular, Tema.YaziGri, 33, 70));

        kart.Controls.Add(Tema.AlanBasligi("Ad Soyad", 32, 112));
        txtAdSoyad = Tema.MetinKutusu(32, 135, 336);
        kart.Controls.Add(txtAdSoyad);

        kart.Controls.Add(Tema.AlanBasligi("E-posta", 32, 178));
        txtKayitEmail = Tema.MetinKutusu(32, 201, 336);
        kart.Controls.Add(txtKayitEmail);

        kart.Controls.Add(Tema.AlanBasligi("Şifre (en az 6 karakter)", 32, 244));
        txtKayitSifre = Tema.MetinKutusu(32, 267, 336, sifre: true);
        kart.Controls.Add(txtKayitSifre);

        kart.Controls.Add(Tema.AlanBasligi("Şifre Tekrar", 32, 310));
        txtKayitSifreTekrar = Tema.MetinKutusu(32, 333, 336, sifre: true);
        kart.Controls.Add(txtKayitSifreTekrar);

        btnKayit = new ModernButon { Text = "Üye Ol", Location = new Point(32, 390), Size = new Size(336, 44) };
        btnKayit.Click += BtnKayit_Click;
        kart.Controls.Add(btnKayit);

        var link = new LinkLabel
        {
            Text = "Zaten üye misin? Giriş yap",
            Location = new Point(32, 452),
            AutoSize = true,
            LinkColor = Tema.LacivertAcik,
            ActiveLinkColor = Tema.Lacivert,
            LinkBehavior = LinkBehavior.HoverUnderline,
            Font = Tema.Yazi(10)
        };
        link.LinkClicked += (s, e) => KartDegistir(kayitGoster: false);
        kart.Controls.Add(link);

        return kart;
    }

    private void KartDegistir(bool kayitGoster)
    {
        girisKarti.Visible = !kayitGoster;
        kayitKarti.Visible = kayitGoster;
        AcceptButton = kayitGoster ? btnKayit : btnGiris;
    }

    private void BtnGiris_Click(object sender, EventArgs e)
    {
        string email = txtGirisEmail.Text.Trim();
        string sifre = txtGirisSifre.Text;

        if (email == "" || sifre == "")
        {
            MessageBox.Show("Lütfen e-posta ve şifrenizi girin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            Kullanici kullanici = Veritabani.GirisYap(email, sifre);
            if (kullanici == null)
            {
                MessageBox.Show("E-posta veya şifre hatalı.", "Giriş Başarısız", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            txtGirisSifre.Clear();

            // Role göre ilgili paneli aç; panel kapanınca (çıkış) giriş ekranına dön
            Form panel = kullanici.AdminMi ? new AdminForm(kullanici) : new KullaniciForm(kullanici);
            Hide();
            panel.ShowDialog();
            panel.Dispose();
            Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Giriş sırasında hata oluştu:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BtnKayit_Click(object sender, EventArgs e)
    {
        string adSoyad = txtAdSoyad.Text.Trim();
        string email = txtKayitEmail.Text.Trim();
        string sifre = txtKayitSifre.Text;

        // Temel doğrulamalar
        if (adSoyad.Length < 3)
        {
            MessageBox.Show("Lütfen adınızı ve soyadınızı girin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (!email.Contains('@') || !email.Contains('.') || email.Length < 6)
        {
            MessageBox.Show("Lütfen geçerli bir e-posta adresi girin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (sifre.Length < 6)
        {
            MessageBox.Show("Şifre en az 6 karakter olmalıdır.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (sifre != txtKayitSifreTekrar.Text)
        {
            MessageBox.Show("Şifreler birbiriyle eşleşmiyor.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            if (Veritabani.EmailKayitliMi(email))
            {
                MessageBox.Show("Bu e-posta adresiyle zaten bir hesap var.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Veritabani.KullaniciEkle(adSoyad, email, sifre);
            MessageBox.Show("Üyeliğiniz oluşturuldu. Şimdi giriş yapabilirsiniz.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);

            // Formu temizle ve giriş kartına geç
            txtGirisEmail.Text = email;
            txtAdSoyad.Clear(); txtKayitEmail.Clear(); txtKayitSifre.Clear(); txtKayitSifreTekrar.Clear();
            KartDegistir(kayitGoster: false);
            txtGirisSifre.Focus();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Kayıt sırasında hata oluştu:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
