using System.Security.Cryptography;
using System.Text;

namespace Catalog.Api.Import;

/// <summary>032: Gtin-boş satıra deterministik sentetik kimlik — `KY-{sha256(Ad|Marka) ilk 16 hex}`.
/// Yeniden-koşuda AYNI değer (insert-only idempotensi). Hex, CoverKey allowlist'ine uyar.</summary>
public static class SyntheticGtin
{
    public static string Create(string name, string? brand)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{name}|{brand}"));
        return $"KY-{Convert.ToHexString(hash)[..16]}";
    }
}
