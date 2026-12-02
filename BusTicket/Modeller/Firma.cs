namespace BusTicket.Modeller;

// Otobüs firmasını temsil eder.
public class Firma
{
    public int Id { get; set; }
    public string FirmaAdi { get; set; }
    public int SeferSayisi { get; set; }   // Listelemede gösterilen bilgi

    // ComboBox içinde firma adının görünmesi için
    public override string ToString() => FirmaAdi;
}
