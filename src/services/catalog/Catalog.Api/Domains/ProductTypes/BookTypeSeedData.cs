namespace Catalog.Api.Domains.ProductTypes;

// 030: BOOK tip şeması tohumu — eski BookTaxonomy (021) kapalı sözlükleri BİREBİR şemaya taşınır
// (tur 20 · ton 20 · seviye 9 · konu 49 = 98 değer) + TEK-HEDEFLİ takma-adlar (import sapmaları +
// net sorgu sinonimleri). Çok-hedefli fan-out sinonimleri ("kara"→karanlık∨mizahi) şemaya GİRMEZ —
// alias tek kanoniğe eşler; fan-out LLM/BM25 metin yolunda yaşar. Statik holder (Program.cs'te
// inline veri durmaz — konvansiyon); seeder BookTypeSeeder.
public static class BookTypeSeedData
{
    public const string TypeName = "BOOK";
    public const string Unknown = "belirsiz";

    public static readonly string[] Genres =
    [
        "roman", "novella/uzun öykü", "öykü", "şiir", "deneme", "düşünce/felsefe yazısı",
        "biyografi", "otobiyografi/anı", "günlük/mektup", "tiyatro/oyun", "inceleme/araştırma",
        "tarih anlatısı", "gezi yazısı", "röportaj/söyleşi", "başvuru/kılavuz/ders",
        "çocuk resimli kitap", "çizgi roman/grafik roman", "antoloji/derleme", "diğer", Unknown,
    ];

    public static readonly string[] Moods =
    [
        "macera dolu", "gerilimli/sürükleyici", "hüzünlü/melankolik", "karanlık",
        "tedirgin edici", "eğlenceli/komik", "sıcak/samimi", "romantik", "ironik/alaycı",
        "lirik/şiirsel", "epik/destansı", "felsefi/varoluşsal", "ağır/düşündürücü", "nostaljik",
        "gizemli", "deneysel/avangard", "didaktik/öğretici", "ciddi/akademik", "mizahi/absürt",
        "pastoral/sakin",
    ];

    public static readonly string[] AudienceLevels =
    [
        "çocuk (0-3)", "çocuk (4-6)", "çocuk (7-10)", "çocuk (10-12)",
        "genç yetişkin", "yetişkin-giriş", "yetişkin-orta", "yetişkin-ileri", Unknown,
    ];

    public static readonly string[] Themes =
    [
        "aşk/romantizm", "aile", "arkadaşlık", "büyüme/olgunlaşma", "kimlik",
        "yalnızlık/yabancılaşma", "ölüm/kayıp", "göç/sürgün", "savaş/barış", "şiddet/savaş",
        "suç/adalet", "siyaset", "güç/iktidar", "özgürlük", "toplumsal yaşam",
        "sınıf/tabakalaşma", "din/inanç", "ahlak/etik", "varoluş/anlam arayışı", "doğa/çevre",
        "bilim/keşif", "teknoloji/yapay zeka", "sanat/yaratıcılık", "dil/edebiyat",
        "tarih/bellek", "eğitim/öğrenme", "spor", "yeme-içme kültürü", "arzu/tutku",
        "korku/doğaüstü", "distopya/ütopya", "mizah/hiciv", "kader/tesadüf", "insan ilişkileri",
        "cesaret/mücadele", "iş/kariyer", "para/ekonomi", "gençlik/isyan", "cinsellik",
        "ruhsal gelişim", "deliliğin sınırları", "zaman/mekan", "emek/işçilik", "hayvan/doğa",
        "gündelik yaşam", "oyun/eğlence", "macera", "feminist bakış", "kolonyalizm/sömürgecilik",
    ];

    // Tek-hedefli takma-adlar: eski import sapmaları (MoodAliases/ThemeAliases/AudienceLevelAliases)
    // + eski sorgu sinonimlerinin TEK-hedefli olanları (çoğul fan-out girmez).
    public static readonly IReadOnlyDictionary<string, string> MoodAliases = new Dictionary<string, string>
    {
        ["mizahi"] = "mizahi/absürt", ["mizah"] = "mizahi/absürt", ["absürt"] = "mizahi/absürt",
        ["ironik/hicivli"] = "ironik/alaycı", ["hiciv"] = "ironik/alaycı", ["ironik"] = "ironik/alaycı",
        ["alaycı"] = "ironik/alaycı",
        ["sakin/tefekkür"] = "pastoral/sakin",
        ["samimi/sohbet tonu"] = "sıcak/samimi",
        ["duygusal/dokunaklı"] = "hüzünlü/melankolik", ["hüzünlü"] = "hüzünlü/melankolik",
        ["melankolik"] = "hüzünlü/melankolik",
        ["komik"] = "eğlenceli/komik", ["komedi"] = "eğlenceli/komik", ["güldürü"] = "eğlenceli/komik",
        ["eğlenceli"] = "eğlenceli/komik", ["neşeli"] = "eğlenceli/komik",
        ["kasvetli"] = "karanlık",
        ["gerilim"] = "gerilimli/sürükleyici", ["sürükleyici"] = "gerilimli/sürükleyici",
        ["şiirsel"] = "lirik/şiirsel", ["lirik"] = "lirik/şiirsel",
        ["felsefi"] = "felsefi/varoluşsal",
        ["akademik"] = "ciddi/akademik",
        ["gizem"] = "gizemli",
        ["ürkütücü"] = "tedirgin edici",
    };

    public static readonly IReadOnlyDictionary<string, string> GenreAliases = new Dictionary<string, string>
    {
        ["hikaye"] = "öykü", ["hikâye"] = "öykü", ["öyküler"] = "öykü",
        ["novella"] = "novella/uzun öykü",
        ["felsefe"] = "düşünce/felsefe yazısı",
        ["anı"] = "otobiyografi/anı",
        ["mektup"] = "günlük/mektup", ["günlük"] = "günlük/mektup",
        ["oyun"] = "tiyatro/oyun", ["tiyatro"] = "tiyatro/oyun",
        ["inceleme"] = "inceleme/araştırma", ["araştırma"] = "inceleme/araştırma",
        ["gezi"] = "gezi yazısı",
        ["söyleşi"] = "röportaj/söyleşi", ["röportaj"] = "röportaj/söyleşi",
        ["antoloji"] = "antoloji/derleme", ["derleme"] = "antoloji/derleme",
    };

    public static readonly IReadOnlyDictionary<string, string> ThemeAliases = new Dictionary<string, string>
    {
        ["tarih"] = "tarih/bellek", ["bellek/geçmiş"] = "tarih/bellek", ["tarihi-kurgu"] = "tarih/bellek",
        ["bellek"] = "tarih/bellek",
        ["suç"] = "suç/adalet", ["adalet/vicdan"] = "suç/adalet", ["hukuk"] = "suç/adalet",
        ["adalet"] = "suç/adalet",
        ["dostluk"] = "arkadaşlık",
        ["eğitim"] = "eğitim/öğrenme",
        ["hayvanlar"] = "hayvan/doğa",
        ["aşk/ilişkiler"] = "aşk/romantizm", ["aşk"] = "aşk/romantizm", ["romantizm"] = "aşk/romantizm",
        ["kimlik/arayış"] = "kimlik",
        ["ekonomi"] = "para/ekonomi", ["para"] = "para/ekonomi",
        ["yaşlılık/ölüm"] = "ölüm/kayıp", ["ölüm"] = "ölüm/kayıp",
        ["sınıf/yoksulluk"] = "sınıf/tabakalaşma",
        ["bilim/teknoloji"] = "bilim/keşif", ["bilim"] = "bilim/keşif",
        ["büyüme/ergenlik"] = "büyüme/olgunlaşma",
        ["kadın/toplumsal cinsiyet"] = "feminist bakış", ["feminizm"] = "feminist bakış",
        ["psikoloji"] = "ruhsal gelişim", ["kişisel gelişim"] = "ruhsal gelişim",
        ["delilik/akıl"] = "deliliğin sınırları",
        ["sosyoloji"] = "toplumsal yaşam",
        ["sanat/edebiyat tarihi"] = "sanat/yaratıcılık", ["sanat"] = "sanat/yaratıcılık",
        ["din bilimleri"] = "din/inanç", ["din"] = "din/inanç", ["inanç"] = "din/inanç",
        ["distopya"] = "distopya/ütopya", ["ütopya"] = "distopya/ütopya",
        ["varoluş"] = "varoluş/anlam arayışı",
        ["çevre"] = "doğa/çevre",
        ["teknoloji"] = "teknoloji/yapay zeka",
        ["korku"] = "korku/doğaüstü",
        ["gençlik"] = "gençlik/isyan",
        ["yalnızlık"] = "yalnızlık/yabancılaşma",
        ["göç"] = "göç/sürgün",
        ["cesaret"] = "cesaret/mücadele",
    };

    public static readonly IReadOnlyDictionary<string, string> AudienceLevelAliases = new Dictionary<string, string>
    {
        ["yetişkin-ileri/akademik"] = "yetişkin-ileri",
        ["genç (13–17)"] = "genç yetişkin",
        ["çocuk (7–12)"] = "çocuk (7-10)",
        ["okul öncesi (0–6)"] = "çocuk (4-6)",
    };

    /// <summary>BOOK ProductType'ını tohum verisiyle kurar (SAF — DB yok; seeder/test paylaşır).
    /// Facet'ler: genre(tek)+mood(çoklu)+audience(tek)+theme(çoklu) kapalı sözlük+alias;
    /// author(çoklu)+publisher(tek)+language(tek) serbest metin.</summary>
    public static ProductType Build()
    {
        var book = ProductType.Create(TypeName).Data!;

        AddClosed(book, "genre", allowsMultiple: false, Genres, GenreAliases);
        AddClosed(book, "mood", allowsMultiple: true, Moods, MoodAliases);
        AddClosed(book, "audience", allowsMultiple: false, AudienceLevels, AudienceLevelAliases);
        AddClosed(book, "theme", allowsMultiple: true, Themes, ThemeAliases);

        book.AddAttribute(AttributeDefinition.Create("author", AttributeRole.Facet, false,
            allowedValues: null, allowsMultiple: true).Data!);
        book.AddAttribute(AttributeDefinition.Create("publisher", AttributeRole.Facet, false).Data!);
        book.AddAttribute(AttributeDefinition.Create("language", AttributeRole.Facet, false).Data!);
        return book;
    }

    private static void AddClosed(ProductType type, string key, bool allowsMultiple,
        string[] values, IReadOnlyDictionary<string, string> aliases)
    {
        var def = AttributeDefinition.Create(key, AttributeRole.Facet, false, values, allowsMultiple).Data!;
        foreach (var (alias, canonical) in aliases)
            def.AddAlias(alias, canonical);
        type.AddAttribute(def);
    }
}
