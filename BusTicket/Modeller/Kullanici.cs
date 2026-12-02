namespace BusTicket.Modeller;

// Sisteme kayıtlı bir kullanıcıyı (yolcu veya yönetici) temsil eder.
public class Kullanici
{
    public int Id { get; set; }
    public string AdSoyad { get; set; }
    public string Email { get; set; }
    public string SifreHash { get; set; }
    public string Rol { get; set; }   // "Admin" veya "Kullanici"

    public bool AdminMi => Rol == "Admin";
}
