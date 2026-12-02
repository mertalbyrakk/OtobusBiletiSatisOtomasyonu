using System.Security.Cryptography;

namespace BusTicket.Veri;

// Şifreleri .NET'in hazır PBKDF2 (SHA-256) algoritmasıyla hashler.
// Veritabanında asla düz metin şifre tutulmaz.
public static class SifreYardimcisi
{
    private const int Iterasyon = 100_000;
    private const int TuzBoyutu = 16;   // byte
    private const int HashBoyutu = 32;  // byte

    // Kayıt biçimi: "iterasyon.tuz.hash" (tuz ve hash Base64)
    public static string Hashle(string sifre)
    {
        byte[] tuz = RandomNumberGenerator.GetBytes(TuzBoyutu);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(sifre, tuz, Iterasyon, HashAlgorithmName.SHA256, HashBoyutu);
        return $"{Iterasyon}.{Convert.ToBase64String(tuz)}.{Convert.ToBase64String(hash)}";
    }

    // Girilen şifreyi kayıtlı hash ile karşılaştırır.
    public static bool Dogrula(string sifre, string kayitliHash)
    {
        string[] parcalar = kayitliHash.Split('.');
        if (parcalar.Length != 3)
            return false;

        int iterasyon = int.Parse(parcalar[0]);
        byte[] tuz = Convert.FromBase64String(parcalar[1]);
        byte[] beklenen = Convert.FromBase64String(parcalar[2]);

        byte[] hesaplanan = Rfc2898DeriveBytes.Pbkdf2(sifre, tuz, iterasyon, HashAlgorithmName.SHA256, beklenen.Length);

        // Zamanlama saldırılarına karşı sabit süreli karşılaştırma
        return CryptographicOperations.FixedTimeEquals(hesaplanan, beklenen);
    }
}
