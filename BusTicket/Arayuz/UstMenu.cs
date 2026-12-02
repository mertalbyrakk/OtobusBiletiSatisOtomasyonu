namespace BusTicket.Arayuz;

// Kullanıcı ve admin panellerinin üstündeki ortak menü çubuğu
public class UstMenu : Panel
{
    private readonly List<ModernButon> menuButonlari = new();

    // Menüden bir sayfa seçildiğinde sayfanın sırası ile tetiklenir
    public event EventHandler<int> MenuSecildi;
    public event EventHandler CikisTiklandi;

    public UstMenu(string kullaniciAdi, string rolMetni, params string[] menuler)
    {
        Dock = DockStyle.Top;
        Height = 72;
        Width = 1200; // Sağa yaslı kontroller bu genişliğe göre yerleşir
        BackColor = Color.White;

        Controls.Add(new Logo { Location = new Point(28, 14) });

        // Menü butonları
        int x = 250;
        for (int i = 0; i < menuler.Length; i++)
        {
            int sira = i;
            var buton = new ModernButon
            {
                Text = menuler[i],
                Location = new Point(x, 16),
                Size = new Size(TextRenderer.MeasureText(menuler[i], Tema.Yazi(10, FontStyle.Bold)).Width + 36, 40)
            };
            buton.Click += (s, e) => Sec(sira);
            menuButonlari.Add(buton);
            Controls.Add(buton);
            x += buton.Width + 6;
        }

        // Sağ tarafta kullanıcı bilgisi ve çıkış butonu
        var lblAd = new Label
        {
            Text = kullaniciAdi,
            Font = Tema.Yazi(10, FontStyle.Bold),
            ForeColor = Tema.YaziKoyu,
            TextAlign = ContentAlignment.MiddleRight,
            Bounds = new Rectangle(Width - 450, 14, 290, 22),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        var lblRol = new Label
        {
            Text = rolMetni,
            Font = Tema.Yazi(9),
            ForeColor = Tema.YaziGri,
            TextAlign = ContentAlignment.MiddleRight,
            Bounds = new Rectangle(Width - 450, 36, 290, 20),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        Controls.Add(lblAd);
        Controls.Add(lblRol);

        var btnCikis = Tema.IkincilButon("Çıkış Yap");
        btnCikis.Location = new Point(Width - 150, 16);
        btnCikis.Size = new Size(122, 40);
        btnCikis.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnCikis.Click += (s, e) => CikisTiklandi?.Invoke(this, EventArgs.Empty);
        Controls.Add(btnCikis);
    }

    // Seçili menüyü vurgular ve olayı tetikler
    public void Sec(int sira)
    {
        for (int i = 0; i < menuButonlari.Count; i++)
        {
            bool secili = i == sira;
            menuButonlari[i].AnaRenk = secili ? Tema.AcikGri : Color.White;
            menuButonlari[i].YaziRengi = secili ? Tema.Lacivert : Tema.YaziGri;
            menuButonlari[i].Invalidate();
        }
        MenuSecildi?.Invoke(this, sira);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        // Alt kenar çizgisi
        using var kalem = new Pen(Tema.Kenarlik);
        e.Graphics.DrawLine(kalem, 0, Height - 1, Width, Height - 1);
    }
}
