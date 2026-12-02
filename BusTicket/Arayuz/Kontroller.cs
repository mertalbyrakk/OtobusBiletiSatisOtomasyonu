using System.Drawing.Drawing2D;

namespace BusTicket.Arayuz;

// Köşeleri yuvarlatılmış beyaz kart paneli
public class KartPanel : Panel
{
    public int Yaricap { get; set; } = 14;
    public Color KenarRengi { get; set; } = Tema.Kenarlik;

    public KartPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        // Köşelerde arkadaki rengin görünmesi için önce ebeveynin rengi boyanır
        e.Graphics.Clear(Parent?.BackColor ?? Tema.Arkaplan);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        using var yol = Tema.YuvarlakDortgen(new Rectangle(0, 0, Width - 1, Height - 1), Yaricap);
        using var firca = new SolidBrush(BackColor);
        using var kalem = new Pen(KenarRengi);
        e.Graphics.FillPath(firca, yol);
        e.Graphics.DrawPath(kalem, yol);
    }
}

// Yuvarlak köşeli, sade buton
public class ModernButon : Button
{
    private bool fareUzerinde;

    public Color AnaRenk { get; set; } = Tema.Lacivert;
    public Color YaziRengi { get; set; } = Color.White;
    public int Yaricap { get; set; } = 10;

    public ModernButon()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Font = Tema.Yazi(10, FontStyle.Bold);
        Cursor = Cursors.Hand;
        Size = new Size(140, 40);
    }

    protected override void OnMouseEnter(EventArgs e) { fareUzerinde = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { fareUzerinde = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Color.White);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        Color zemin = AnaRenk;
        Color yazi = YaziRengi;
        if (!Enabled)
        {
            zemin = Color.FromArgb(214, 219, 228);
            yazi = Color.FromArgb(140, 148, 160);
        }
        else if (fareUzerinde)
        {
            zemin = ControlPaint.Light(AnaRenk, 0.15f);
        }

        using var yol = Tema.YuvarlakDortgen(new Rectangle(0, 0, Width - 1, Height - 1), Yaricap);
        using var firca = new SolidBrush(zemin);
        g.FillPath(firca, yol);

        TextRenderer.DrawText(g, Text, Font, ClientRectangle, yazi,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

// Uygulama logosu: lacivert kare içinde küçük otobüs + "BusTicket" yazısı
public class Logo : Control
{
    // true ise koyu zemin üstünde beyaz renkli çizilir
    public bool AcikRenk { get; set; }

    public Logo()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        Size = new Size(200, 44);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Color.White);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        Color kutuRengi = AcikRenk ? Color.White : Tema.LacivertAcik;
        Color otobusRengi = AcikRenk ? Tema.Lacivert : Color.White;
        Color yaziRengi = AcikRenk ? Color.White : Tema.Lacivert;

        // Kare
        using (var yol = Tema.YuvarlakDortgen(new Rectangle(0, 2, 40, 40), 10))
        using (var firca = new SolidBrush(kutuRengi))
            g.FillPath(firca, yol);

        // Basit otobüs çizimi
        using (var firca = new SolidBrush(otobusRengi))
        {
            using (var govde = Tema.YuvarlakDortgen(new Rectangle(8, 12, 24, 17), 4))
                g.FillPath(firca, govde);
            g.FillEllipse(firca, 11, 29, 6, 6);
            g.FillEllipse(firca, 23, 29, 6, 6);
        }
        using (var cam = new SolidBrush(kutuRengi))
        {
            g.FillRectangle(cam, 11, 15, 8, 6);
            g.FillRectangle(cam, 21, 15, 8, 6);
        }

        using var font = Tema.Yazi(16, FontStyle.Bold);
        TextRenderer.DrawText(g, "BusTicket", font, new Point(48, 6), yaziRengi);
    }
}

public enum KoltukDurumu { Bos, Dolu, Secili }

// Otobüs planındaki tek bir koltuk. Sağ taraftaki şerit koltuğun sırtlığıdır
// (otobüsün önü solda olduğu için yolcular sola bakar).
public class KoltukKontrol : Control
{
    private KoltukDurumu durum;
    private bool fareUzerinde;

    public int KoltukNo { get; }

    public KoltukDurumu Durum
    {
        get => durum;
        set
        {
            durum = value;
            Cursor = value == KoltukDurumu.Dolu ? Cursors.No : Cursors.Hand;
            Invalidate();
        }
    }

    public KoltukKontrol(int koltukNo)
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        KoltukNo = koltukNo;
        Size = new Size(42, 40);
        Font = Tema.Yazi(9, FontStyle.Bold);
        Durum = KoltukDurumu.Bos;
    }

    protected override void OnMouseEnter(EventArgs e) { fareUzerinde = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { fareUzerinde = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Color.White);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        Color zemin, kenar, yazi;
        switch (durum)
        {
            case KoltukDurumu.Dolu:
                zemin = Tema.KoltukDolu; kenar = Color.FromArgb(226, 160, 160); yazi = Color.FromArgb(150, 60, 60);
                break;
            case KoltukDurumu.Secili:
                zemin = Tema.KoltukSecili; kenar = Tema.Lacivert; yazi = Color.White;
                break;
            default:
                zemin = fareUzerinde ? Color.FromArgb(230, 237, 250) : Tema.KoltukBos;
                kenar = Color.FromArgb(176, 188, 210); yazi = Tema.LacivertAcik;
                break;
        }

        var oturak = new Rectangle(1, 1, Width - 10, Height - 3);
        var sirtlik = new Rectangle(Width - 8, 3, 6, Height - 7);

        using var firca = new SolidBrush(zemin);
        using var kalem = new Pen(kenar, 1.2f);
        using (var yol = Tema.YuvarlakDortgen(oturak, 7))
        {
            g.FillPath(firca, yol);
            g.DrawPath(kalem, yol);
        }
        using (var yol = Tema.YuvarlakDortgen(sirtlik, 3))
        {
            g.FillPath(firca, yol);
            g.DrawPath(kalem, yol);
        }

        // Numarası 0 olan koltuk sadece renk açıklaması (lejant) içindir, numara yazılmaz
        if (KoltukNo > 0)
            TextRenderer.DrawText(g, KoltukNo.ToString(), Font, oturak, yazi,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

// Koltukların yerleştirildiği otobüs gövdesi (önü solda)
public class OtobusPaneli : Panel
{
    public const int OnBolumGenisligi = 104;

    public OtobusPaneli()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.FromArgb(250, 251, 253);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Color.White);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // Gövde (ön tarafı daha yuvarlak)
        var govde = new Rectangle(1, 1, Width - 3, Height - 3);
        using (var yol = Tema.YuvarlakDortgen(govde, 22))
        using (var firca = new SolidBrush(BackColor))
        using (var kalem = new Pen(Color.FromArgb(160, 172, 196), 2f))
        {
            g.FillPath(firca, yol);
            g.DrawPath(kalem, yol);
        }

        // Ön cam
        using (var cam = new Pen(Color.FromArgb(190, 205, 230), 5f))
            g.DrawLine(cam, 8, 30, 8, Height - 30);

        // Kapı (sağ taraf = üst kenar)
        using (var kapi = new SolidBrush(Color.FromArgb(222, 230, 244)))
            g.FillRectangle(kapi, 30, 0, 50, 5);
        using (var font = Tema.Yazi(7.5f))
            TextRenderer.DrawText(g, "KAPI", font, new Rectangle(30, 8, 50, 14), Tema.YaziGri, TextFormatFlags.HorizontalCenter);

        // Şoför direksiyonu (sol taraf = alt kenar)
        int dx = 34, dy = Height - 66;
        using (var kalem = new Pen(Tema.YaziGri, 3f))
        {
            g.DrawEllipse(kalem, dx, dy, 34, 34);
            g.DrawLine(kalem, dx + 17, dy + 17, dx + 17, dy + 34);
            g.DrawLine(kalem, dx + 2, dy + 13, dx + 32, dy + 13);
        }
        using (var font = Tema.Yazi(7.5f))
            TextRenderer.DrawText(g, "ŞOFÖR", font, new Rectangle(dx - 8, dy - 18, 50, 14), Tema.YaziGri, TextFormatFlags.HorizontalCenter);

        // Ön bölüm ile yolcu bölümü arasındaki kesikli çizgi
        using (var kesikli = new Pen(Tema.Kenarlik, 2f) { DashStyle = DashStyle.Dash })
            g.DrawLine(kesikli, OnBolumGenisligi - 8, 12, OnBolumGenisligi - 8, Height - 12);
    }
}
