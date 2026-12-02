namespace BusTicket.Modeller;

// Admin panelindeki genel bakış istatistiklerini taşır.
public class SatisOzeti
{
    public decimal ToplamTutar { get; set; }
    public int BiletSayisi { get; set; }
    public int ToplamKoltuk { get; set; }
    public int AktifSeferSayisi { get; set; }

    public double DolulukOrani =>
        ToplamKoltuk == 0 ? 0 : BiletSayisi * 100.0 / ToplamKoltuk;
}
