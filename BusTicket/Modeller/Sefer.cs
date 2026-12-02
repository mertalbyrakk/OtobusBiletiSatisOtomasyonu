namespace BusTicket.Modeller;

// Bir otobüs seferini temsil eder.
public class Sefer
{
    // Uygulamada seçilebilen şehirler
    public static readonly string[] Sehirler =
    {
        "Adana", "Ankara", "Antalya", "Bursa", "Eskişehir",
        "İstanbul", "İzmir", "Kocaeli", "Konya", "Samsun", "Trabzon"
    };

    public int Id { get; set; }
    public int FirmaId { get; set; }
    public string FirmaAdi { get; set; }
    public string Nereden { get; set; }
    public string Nereye { get; set; }
    public DateTime KalkisZamani { get; set; }
    public int SureDakika { get; set; }
    public decimal Fiyat { get; set; }
    public int KoltukSayisi { get; set; }
    public int SatilanKoltuk { get; set; }

    public DateTime VarisZamani => KalkisZamani.AddMinutes(SureDakika);
    public int BosKoltuk => KoltukSayisi - SatilanKoltuk;

    public double DolulukOrani =>
        KoltukSayisi == 0 ? 0 : SatilanKoltuk * 100.0 / KoltukSayisi;

    public string SureMetni => $"{SureDakika / 60} sa {SureDakika % 60:00} dk";
}
