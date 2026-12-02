using System.Globalization;
using BusTicket.Formlar;
using BusTicket.Veri;

namespace BusTicket;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Tarih ve para biçimleri Türkçe olsun
        var turkce = new CultureInfo("tr-TR");
        CultureInfo.DefaultThreadCurrentCulture = turkce;
        CultureInfo.DefaultThreadCurrentUICulture = turkce;
        Thread.CurrentThread.CurrentCulture = turkce;
        Thread.CurrentThread.CurrentUICulture = turkce;

        try
        {
            // Tabloları oluştur, ilk çalıştırmada örnek verileri ekle
            Veritabani.Hazirla();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Veritabanı hazırlanırken hata oluştu:\n" + ex.Message,
                "BusTicket", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        Application.Run(new GirisForm());
    }
}
