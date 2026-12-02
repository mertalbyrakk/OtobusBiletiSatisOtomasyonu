using System.Drawing.Drawing2D;

namespace BusTicket.Arayuz;

// Uygulamanın renkleri, yazı tipleri ve sık kullanılan kontrol ayarları burada tutulur.
// Böylece tüm ekranlar aynı görünüme sahip olur.
public static class Tema
{
    // Renk paleti: beyaz, açık gri ve lacivert
    public static readonly Color Lacivert = Color.FromArgb(22, 36, 71);
    public static readonly Color LacivertAcik = Color.FromArgb(44, 76, 155);
    public static readonly Color Arkaplan = Color.FromArgb(242, 244, 248);
    public static readonly Color AcikGri = Color.FromArgb(232, 236, 243);
    public static readonly Color Kenarlik = Color.FromArgb(222, 227, 236);
    public static readonly Color YaziKoyu = Color.FromArgb(30, 41, 59);
    public static readonly Color YaziGri = Color.FromArgb(107, 114, 128);
    public static readonly Color Kirmizi = Color.FromArgb(200, 55, 65);
    public static readonly Color Yesil = Color.FromArgb(22, 128, 74);

    // Koltuk renkleri
    public static readonly Color KoltukBos = Color.White;
    public static readonly Color KoltukDolu = Color.FromArgb(244, 204, 204);
    public static readonly Color KoltukSecili = LacivertAcik;

    public static Font Yazi(float boyut, FontStyle stil = FontStyle.Regular)
    {
        return new Font("Segoe UI", boyut, stil);
    }

    // Köşeleri yuvarlatılmış dikdörtgen çizim yolu
    public static GraphicsPath YuvarlakDortgen(Rectangle r, int yaricap)
    {
        int cap = Math.Max(2, Math.Min(yaricap * 2, Math.Min(r.Width, r.Height)));
        var yol = new GraphicsPath();
        yol.AddArc(r.X, r.Y, cap, cap, 180, 90);
        yol.AddArc(r.Right - cap, r.Y, cap, cap, 270, 90);
        yol.AddArc(r.Right - cap, r.Bottom - cap, cap, cap, 0, 90);
        yol.AddArc(r.X, r.Bottom - cap, cap, cap, 90, 90);
        yol.CloseFigure();
        return yol;
    }

    // Para tutarını Türkçe biçimde yazar: 1.250 TL
    public static string Para(decimal tutar)
    {
        return tutar % 1 == 0 ? $"{tutar:N0} TL" : $"{tutar:N2} TL";
    }

    // ---------- Kontrol oluşturma yardımcıları ----------

    public static Label Etiket(string metin, float boyut, FontStyle stil, Color renk, int x, int y)
    {
        return new Label
        {
            Text = metin,
            Font = Yazi(boyut, stil),
            ForeColor = renk,
            AutoSize = true,
            Location = new Point(x, y)
        };
    }

    // Form alanlarının üstündeki küçük başlık
    public static Label AlanBasligi(string metin, int x, int y)
    {
        return Etiket(metin, 9.5f, FontStyle.Bold, YaziGri, x, y);
    }

    public static TextBox MetinKutusu(int x, int y, int genislik, bool sifre = false)
    {
        return new TextBox
        {
            Location = new Point(x, y),
            Width = genislik,
            Font = Yazi(11),
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.FromArgb(248, 250, 252),
            UseSystemPasswordChar = sifre
        };
    }

    public static ComboBox SecimKutusu(int x, int y, int genislik)
    {
        return new ComboBox
        {
            Location = new Point(x, y),
            Width = genislik,
            Font = Yazi(11),
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = FlatStyle.Flat
        };
    }

    public static NumericUpDown SayiKutusu(int x, int y, int genislik, int min, int max, int artis, int deger)
    {
        return new NumericUpDown
        {
            Location = new Point(x, y),
            Width = genislik,
            Font = Yazi(11),
            Minimum = min,
            Maximum = max,
            Increment = artis,
            Value = deger,
            BorderStyle = BorderStyle.FixedSingle,
            ThousandsSeparator = true
        };
    }

    // İkincil (açık gri) buton
    public static ModernButon IkincilButon(string metin)
    {
        return new ModernButon { Text = metin, AnaRenk = AcikGri, YaziRengi = Lacivert };
    }

    // DataGridView için ortak sade görünüm
    public static void TabloStili(DataGridView tablo)
    {
        tablo.BackgroundColor = Color.White;
        tablo.BorderStyle = BorderStyle.None;
        tablo.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        tablo.GridColor = Kenarlik;
        tablo.EnableHeadersVisualStyles = false;

        tablo.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        tablo.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        tablo.ColumnHeadersHeight = 40;
        tablo.ColumnHeadersDefaultCellStyle.BackColor = Lacivert;
        tablo.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        tablo.ColumnHeadersDefaultCellStyle.SelectionBackColor = Lacivert;
        tablo.ColumnHeadersDefaultCellStyle.Font = Yazi(9.5f, FontStyle.Bold);
        tablo.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 0, 0);
        tablo.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;

        tablo.DefaultCellStyle.Font = Yazi(10);
        tablo.DefaultCellStyle.ForeColor = YaziKoyu;
        tablo.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 228, 247);
        tablo.DefaultCellStyle.SelectionForeColor = YaziKoyu;
        tablo.DefaultCellStyle.Padding = new Padding(8, 0, 0, 0);
        tablo.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);

        tablo.RowTemplate.Height = 36;
        tablo.RowHeadersVisible = false;
        tablo.AllowUserToAddRows = false;
        tablo.AllowUserToDeleteRows = false;
        tablo.AllowUserToResizeRows = false;
        tablo.ReadOnly = true;
        tablo.MultiSelect = false;
        tablo.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        tablo.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
    }

    public static void SutunlariEkle(DataGridView tablo, params string[] basliklar)
    {
        foreach (string baslik in basliklar)
            tablo.Columns.Add(baslik, baslik);
    }
}
