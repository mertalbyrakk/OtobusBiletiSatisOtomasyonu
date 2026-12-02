namespace BusTicket.Modeller;

// Satın alınmış bir bileti temsil eder.
public class Bilet
{
    public int Id { get; set; }
    public int KullaniciId { get; set; }
    public int SeferId { get; set; }
    public int KoltukNo { get; set; }
    public DateTime SatinAlmaTarihi { get; set; }
    public decimal Fiyat { get; set; }

    // Listelerde göstermek için ilişkili tablolardan gelen bilgiler
    public string YolcuAdi { get; set; }
    public string YolcuEmail { get; set; }
    public string FirmaAdi { get; set; }
    public string Nereden { get; set; }
    public string Nereye { get; set; }
    public DateTime KalkisZamani { get; set; }

    public string Guzergah => $"{Nereden} → {Nereye}";
}
