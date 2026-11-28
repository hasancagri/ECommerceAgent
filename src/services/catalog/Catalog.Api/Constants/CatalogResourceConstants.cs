namespace Catalog.Api.Constants;

// Catalog context'ine ozel hata kodu sabitleri (Result pattern: Code sabittir).
// 095: sökülen alan/davranışların guard sabitleri (SKU/Tag/Dimensions/çoklu-kategori/Category
// mutator'ları) modelle birlikte kaldırıldı.
public static class CatalogResourceConstants
{
    public static readonly string RECORD_NOT_FOUND = "COMMON_MESSAGE_RECORD_NOT_FOUND";
    public static readonly string VALUE_EMPTY = "COMMON_MESSAGE_VALUE_EMPTY";
    // 001: popülerlik sayaç guard'ları (negatif sayaç / 0-5 dışı puan).
    public static readonly string VALUE_INVALID = "COMMON_MESSAGE_VALUE_INVALID";

    public static readonly string PRODUCT_NAME_REQUIRED = "CATALOG_PRODUCT_NAME_REQUIRED";
    // 095: kimlik Gtin (ISBN) — Sku söküldü, var oluş guard'ı Gtin'e taşındı.
    public static readonly string PRODUCT_GTIN_REQUIRED = "CATALOG_PRODUCT_GTIN_REQUIRED";
    // 091: fiyat>0 var oluş invariant'ı (Create; fiyat doğumda sabit — 097).
    public static readonly string PRODUCT_PRICE_REQUIRED = "CATALOG_PRODUCT_PRICE_REQUIRED";
    // 095: tek leaf kategori zorunlu (SetCategory boş Id guard'ı; seed "Genel" fallback'iyle doldurur).
    public static readonly string PRODUCT_CATEGORY_REQUIRED = "CATALOG_PRODUCT_CATEGORY_REQUIRED";

    // get-or-create / REST teklik guard'ları (Author/Publisher yüzeyi için saklanır).
    public static readonly string AUTHOR_ALREADY_EXISTS = "CATALOG_AUTHOR_ALREADY_EXISTS";
    public static readonly string PUBLISHER_ALREADY_EXISTS = "CATALOG_PUBLISHER_ALREADY_EXISTS";
    public static readonly string PRODUCT_ISBN_EXISTS = "CATALOG_PRODUCT_ISBN_EXISTS";
    public static readonly string PRODUCT_AUTHOR_REQUIRED = "CATALOG_PRODUCT_AUTHOR_REQUIRED";
    public static readonly string PRODUCT_PUBLISHER_REQUIRED = "CATALOG_PRODUCT_PUBLISHER_REQUIRED";

    // 004: Excel import guard'ları — iş yaşam döngüsü + dosya doğrulama + tek-aktif-iş kuralı.
    public static readonly string IMPORT_STATE_INVALID = "CATALOG_IMPORT_STATE_INVALID";
    public static readonly string IMPORT_FILE_INVALID = "CATALOG_IMPORT_FILE_INVALID";
    public static readonly string IMPORT_ALREADY_RUNNING = "CATALOG_IMPORT_ALREADY_RUNNING";
    public static readonly string IMPORT_JOB_NOT_FOUND = "CATALOG_IMPORT_JOB_NOT_FOUND";

    // 095: kapalı kategori ağacı seed guard'ı — alt kategori adı ağaç-global unique varsayımı
    // ihlalinde seed deterministik hata verir (sessiz çift kayıt üretmez).
    public static readonly string CATEGORY_TREE_CONFLICT = "CATALOG_CATEGORY_TREE_CONFLICT";

    // 030: generik keşif modeli — tip şeması + facet kanonikleştirme guard'ları.
    public static readonly string PRODUCT_TYPE_NAME_REQUIRED = "CATALOG_PRODUCT_TYPE_NAME_REQUIRED";
    public static readonly string ATTRIBUTE_KEY_REQUIRED = "CATALOG_ATTRIBUTE_KEY_REQUIRED";
    public static readonly string ATTRIBUTE_DEFINITION_DUPLICATE = "CATALOG_ATTRIBUTE_DEFINITION_DUPLICATE";
    public static readonly string ALIAS_TARGET_NOT_IN_VOCABULARY = "CATALOG_ALIAS_TARGET_NOT_IN_VOCABULARY";
    public static readonly string PRODUCT_TYPE_NOT_ASSIGNED = "CATALOG_PRODUCT_TYPE_NOT_ASSIGNED";
    public static readonly string FACET_ATTRIBUTE_NOT_IN_SCHEMA = "CATALOG_FACET_ATTRIBUTE_NOT_IN_SCHEMA";
    public static readonly string FACET_VALUE_NOT_ALLOWED = "CATALOG_FACET_VALUE_NOT_ALLOWED";
    public static readonly string BRAND_NAME_REQUIRED = "CATALOG_BRAND_NAME_REQUIRED";
    public static readonly string CATEGORY_NAME_REQUIRED = "CATALOG_CATEGORY_NAME_REQUIRED";
    public static readonly string CATEGORY_SELF_PARENT = "CATALOG_CATEGORY_SELF_PARENT";

    // 031: varyant bacağı — Simple/Grouped tür guard'ları + şema-kanonik kombinasyon.
    public static readonly string PRODUCT_PRICE_ON_GROUPED = "CATALOG_PRODUCT_PRICE_ON_GROUPED";
    public static readonly string PRODUCT_STOCK_ON_GROUPED = "CATALOG_PRODUCT_STOCK_ON_GROUPED";
    public static readonly string PRODUCT_GTIN_ON_GROUPED = "CATALOG_PRODUCT_GTIN_ON_GROUPED";
    public static readonly string PRODUCT_VARIANT_COUNT_ON_SIMPLE = "CATALOG_PRODUCT_VARIANT_COUNT_ON_SIMPLE";
    public static readonly string VARIANT_COMBINATION_EMPTY = "CATALOG_VARIANT_COMBINATION_EMPTY";
    public static readonly string VARIANT_COMBINATION_DUPLICATE = "CATALOG_VARIANT_COMBINATION_DUPLICATE";
    public static readonly string VARIANT_ATTRIBUTE_NOT_IN_SCHEMA = "CATALOG_VARIANT_ATTRIBUTE_NOT_IN_SCHEMA";
    public static readonly string VARIANT_VALUE_NOT_ALLOWED = "CATALOG_VARIANT_VALUE_NOT_ALLOWED";

    // 031: ürün zenginleştirme guard'ları (ölçü/etiket/ilişki).
    public static readonly string DIMENSION_NEGATIVE = "CATALOG_DIMENSION_NEGATIVE";
    public static readonly string TAG_REQUIRED = "CATALOG_TAG_REQUIRED";
    public static readonly string SELF_RELATION = "CATALOG_SELF_RELATION";

    // 031: katalog ticari altyapı (fiyat listesi / vergi / medya / para birimi).
    public static readonly string PRICELIST_NAME_REQUIRED = "CATALOG_PRICELIST_NAME_REQUIRED";
    public static readonly string PRICELIST_VALUE_INVALID = "CATALOG_PRICELIST_VALUE_INVALID";
    public static readonly string PRICELIST_DATE_RANGE_INVALID = "CATALOG_PRICELIST_DATE_RANGE_INVALID";
    public static readonly string TAX_CATEGORY_NAME_REQUIRED = "CATALOG_TAX_CATEGORY_NAME_REQUIRED";
    public static readonly string MEDIA_FILE_NAME_REQUIRED = "CATALOG_MEDIA_FILE_NAME_REQUIRED";
    public static readonly string MEDIA_CONTENT_TYPE_REQUIRED = "CATALOG_MEDIA_CONTENT_TYPE_REQUIRED";
    public static readonly string CURRENCY_CODE_REQUIRED = "CATALOG_CURRENCY_CODE_REQUIRED";
    public static readonly string CURRENCY_RATE_INVALID = "CATALOG_CURRENCY_RATE_INVALID";
}
