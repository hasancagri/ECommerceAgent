using Catalog.Api.Domains.ProductTypes;
using Shouldly;
using Xunit;

namespace Catalog.Api.Tests;

// 032 (İlke VI test-first): product-type-schemas.json → ProductType map'i saf fonksiyon.
// Bozuk artefakt SESSİZCE geçmez — map hatası fırlatır, seeder açılışı durdurur (fail-fast).
public class SchemaSeedDataTests
{
    private static string Json(string typesBody) =>
        $$"""{ "version": "test", "types": [ {{typesBody}} ] }""";

    private const string ApparelBody = """
        {
          "name": "APPAREL", "sector": "giyim",
          "attributes": [
            { "key": "beden", "sourceKey": "(Varyantlar)", "role": "Variant", "closed": true,
              "allowsMultiple": false, "values": ["S", "M", "L"], "aliases": { "small": "S" } },
            { "key": "renk", "sourceKey": "Renk", "role": "Facet", "closed": true,
              "allowsMultiple": false, "values": ["Siyah"], "aliases": { "antrasit": "Siyah" } },
            { "key": "marka", "sourceKey": "marka", "role": "Facet", "closed": false,
              "allowsMultiple": false, "values": [], "aliases": {} }
          ]
        }
        """;

    [Fact]
    public void Parse_ValidArtifact_ReturnsTypesWithSectors()
    {
        var seed = SchemaSeedData.Parse(Json(ApparelBody));

        seed.Types.Count.ShouldBe(1);
        seed.Types[0].Name.ShouldBe("APPAREL");
        seed.Types[0].Sector.ShouldBe("giyim");
        seed.Types[0].Attributes.Count.ShouldBe(3);
    }

    [Fact]
    public void BuildType_ClosedAttribute_CanonicalizesViaVocabAndAlias()
    {
        var type = SchemaSeedData.BuildType(SchemaSeedData.Parse(Json(ApparelBody)).Types[0]);

        var renk = type.Find("renk")!;
        renk.IsClosedVocab.ShouldBeTrue();
        renk.Canonicalize("antrasit").ShouldBe("Siyah");   // alias
        renk.Canonicalize("SİYAH").ShouldBe("Siyah");      // CI direct (InvariantGlobalization: İ→i)
        renk.Canonicalize("mor").ShouldBeNull();           // sözlük-dışı
    }

    [Fact]
    public void BuildType_FreeAttribute_PassesTrimmedValueThrough()
    {
        var type = SchemaSeedData.BuildType(SchemaSeedData.Parse(Json(ApparelBody)).Types[0]);

        var marka = type.Find("marka")!;
        marka.IsClosedVocab.ShouldBeFalse();
        marka.Canonicalize("  Mavi Jeans ").ShouldBe("Mavi Jeans");
    }

    [Fact]
    public void BuildType_VariantRole_MappedToVariantAttribute()
    {
        var seed = SchemaSeedData.Parse(Json(ApparelBody)).Types[0];

        var type = SchemaSeedData.BuildType(seed);

        type.Find("beden")!.Role.ShouldBe(AttributeRole.Variant);
        type.Find("renk")!.Role.ShouldBe(AttributeRole.Facet);
    }

    [Fact]
    public void BuildType_AliasTargetNotInVocabulary_Throws()
    {
        var body = """
            { "name": "BOOK", "sector": "kitap", "attributes": [
              { "key": "cilt", "sourceKey": "Cilt Bilgisi", "role": "Facet", "closed": true,
                "allowsMultiple": false, "values": ["Ciltli"], "aliases": { "karton": "YOK-BÖYLE-DEĞER" } } ] }
            """;

        Should.Throw<InvalidOperationException>(() =>
            SchemaSeedData.BuildType(SchemaSeedData.Parse(Json(body)).Types[0]));
    }

    [Fact]
    public void BuildType_DuplicateKey_Throws()
    {
        var body = """
            { "name": "BOOK", "sector": "kitap", "attributes": [
              { "key": "dil", "sourceKey": "Dil", "role": "Facet", "closed": false, "allowsMultiple": false, "values": [], "aliases": {} },
              { "key": "DİL", "sourceKey": "Dil2", "role": "Facet", "closed": false, "allowsMultiple": false, "values": [], "aliases": {} } ] }
            """;

        Should.Throw<InvalidOperationException>(() =>
            SchemaSeedData.BuildType(SchemaSeedData.Parse(Json(body)).Types[0]));
    }

    [Fact]
    public void BuildType_MultipleVariantAttributes_Throws()
    {
        var body = """
            { "name": "APPAREL", "sector": "giyim", "attributes": [
              { "key": "beden", "sourceKey": "b", "role": "Variant", "closed": true, "allowsMultiple": false, "values": ["S"], "aliases": {} },
              { "key": "renk", "sourceKey": "r", "role": "Variant", "closed": true, "allowsMultiple": false, "values": ["Siyah"], "aliases": {} } ] }
            """;

        Should.Throw<InvalidOperationException>(() =>
            SchemaSeedData.BuildType(SchemaSeedData.Parse(Json(body)).Types[0]));
    }

    [Fact]
    public void BuildType_AllowsMultipleFlag_CarriedToDefinition()
    {
        var body = """
            { "name": "BOOK", "sector": "kitap", "attributes": [
              { "key": "dil", "sourceKey": "Dil", "role": "Facet", "closed": true,
                "allowsMultiple": true, "values": ["Türkçe", "İngilizce"], "aliases": {} } ] }
            """;

        var type = SchemaSeedData.BuildType(SchemaSeedData.Parse(Json(body)).Types[0]);

        type.Find("dil")!.AllowsMultiple.ShouldBeTrue();
    }

    [Fact]
    public void Parse_UnknownRole_Throws()
    {
        var body = """
            { "name": "BOOK", "sector": "kitap", "attributes": [
              { "key": "x", "sourceKey": "x", "role": "Fantastik", "closed": false, "allowsMultiple": false, "values": [], "aliases": {} } ] }
            """;

        Should.Throw<InvalidOperationException>(() =>
            SchemaSeedData.BuildType(SchemaSeedData.Parse(Json(body)).Types[0]));
    }

    [Fact]
    public void Parse_SourceKeyMap_ExposedForWorker()
    {
        var seed = SchemaSeedData.Parse(Json(ApparelBody)).Types[0];

        seed.SourceKeyToCanonical["Renk"].ShouldBe("renk");  // worker Özellikler key eşlemesi
        seed.SourceKeyToCanonical.ContainsKey("(Varyantlar)").ShouldBeFalse(); // varyant ekseni Özellikler'den gelmez
    }
}
