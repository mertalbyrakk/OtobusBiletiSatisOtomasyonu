using System.Drawing.Drawing2D;
using BusTicket.Modeller;

namespace BusTicket.Arayuz;

// Arama sonuçlarında bir seferi gösteren kart
public class SeferKarti : KartPanel
{
    // Firma logoları için renkler
    private static readonly Color[] FirmaRenkleri =
    {
        Color.FromArgb(44, 76, 155), Color.FromArgb(22, 128, 110), Color.FromArgb(180, 83, 9),
        Color.FromArgb(124, 58, 167), Color.FromArgb(190, 50, 80), Color.FromArgb(14, 116, 144)
    };

    public Sefer Sefer { get; }

    // "Koltuk Seç" butonuna basıldığında tetiklenir
    public event EventHandler KoltukSecTiklandi;

    public SeferKarti(Sefer sefer)
    {
        Sefer = sefer;
        Size = new Size(900, 124);
        Margin = new Padding(0, 0, 0, 12);

        // Firma bilgisi
        Controls.Add(Tema.Etiket(sefer.FirmaAdi, 12.5f, FontStyle.Bold, Tema.YaziKoyu, 80, 20));
        Controls.Add(Tema.Etiket($"2+1  ·  {sefer.KoltukSayisi} koltuk", 9.5f, FontStyle.Regular, Tema.YaziGri, 82, 48));

        Color bosRengi = sefer.BosKoltuk <= 5 ? Tema.Kirmizi : Tema.Yesil;
        Controls.Add(Tema.Etiket($"{sefer.BosKoltuk} boş koltuk", 9.5f, FontStyle.Bold, bosRengi, 82, 76));

        // Kalkış
        Controls.Add(Tema.Etiket(sefer.KalkisZamani.ToString("HH:mm"), 18, FontStyle.Bold, Tema.Lacivert, 300, 20));
        Controls.Add(Tema.Etiket(sefer.Nereden, 10, FontStyle.Regular, Tema.YaziGri, 303, 60));
        Controls.Add(Tema.Etiket(sefer.KalkisZamani.ToString("dd MMM ddd"), 9, FontStyle.Regular, Tema.YaziGri, 303, 82));

        // Süre (çizginin üstünde)
        var lblSure = Tema.Etiket(sefer.SureMetni, 9, FontStyle.Regular, Tema.YaziGri, 0, 22);
        lblSure.AutoSize = false;
        lblSure.TextAlign = ContentAlignment.MiddleCenter;
        lblSure.Bounds = new Rectangle(400, 20, 150, 20);
        Controls.Add(lblSure);

        // Varış
        string varis = sefer.VarisZamani.ToString("HH:mm");
        Controls.Add(Tema.Etiket(varis, 18, FontStyle.Bold, Tema.Lacivert, 565, 20));
        Controls.Add(Tema.Etiket(sefer.Nereye, 10, FontStyle.Regular, Tema.YaziGri, 568, 60));
        Controls.Add(Tema.Etiket(sefer.VarisZamani.ToString("dd MMM ddd"), 9, FontStyle.Regular, Tema.YaziGri, 568, 82));

        // Fiyat ve buton (sağa yaslı)
        var lblFiyat = Tema.Etiket(Tema.Para(sefer.Fiyat), 18, FontStyle.Bold, Tema.LacivertAcik, Width - 190, 14);
        lblFiyat.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        Controls.Add(lblFiyat);

        var btnSec = new ModernButon
        {
            Text = sefer.BosKoltuk > 0 ? "Koltuk Seç" : "Dolu",
            Enabled = sefer.BosKoltuk > 0,
            Location = new Point(Width - 190, 64),
            Size = new Size(166, 40),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        btnSec.Click += (s, e) => KoltukSecTiklandi?.Invoke(this, EventArgs.Empty);
        Controls.Add(btnSec);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // Firma logosu: renkli daire içinde baş harf
        Color renk = FirmaRenkleri[Sefer.FirmaId % FirmaRenkleri.Length];
        var daire = new Rectangle(22, 22, 44, 44);
        using (var firca = new SolidBrush(renk))
            g.FillEllipse(firca, daire);
        using (var font = Tema.Yazi(15, FontStyle.Bold))
            TextRenderer.DrawText(g, Sefer.FirmaAdi.Substring(0, 1), font, daire, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

        // Kalkış ile varış arasındaki kesikli çizgi
        int y = 50;
        using (var kalem = new Pen(Color.FromArgb(170, 185, 215), 1.5f) { DashStyle = DashStyle.Dash })
            g.DrawLine(kalem, 405, y, 545, y);
        using (var firca = new SolidBrush(Tema.LacivertAcik))
        {
            g.FillEllipse(firca, 401, y - 4, 8, 8);
            g.FillEllipse(firca, 541, y - 4, 8, 8);
        }

        // Fiyatın altındaki açıklama ile ayırıcı dikey çizgi
        using (var kalem = new Pen(Tema.Kenarlik))
            g.DrawLine(kalem, Width - 214, 18, Width - 214, Height - 18);
    }
}
