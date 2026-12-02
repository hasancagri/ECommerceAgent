namespace Catalog.Api.Import;

// 032: generik ürün import anahtarı. Default KAPALI — worker hiç koşmaz (tek seferlik yük; doğrulama
// bitince tekrar false'a çekilir, quickstart). FilePath yalnız Enabled=true'da anlamlı — koşullu
// zorunluluk DataAnnotations'la ifade edilemez, guard worker'da. Tüketici düz T.
public class ImportOptions
{
    public bool Enabled { get; set; }
    public string? FilePath { get; set; }
}