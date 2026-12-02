namespace Catalog.Api.Domains.ProductTypes;

// 032: tip şemaları açılış tohumu — İDEMPOTENT (tip ADI varsa DOKUNMA; şema evrimi/diff bu dilim
// dışı, yeni dilim ister). Kaynak: insan-onaylı product-type-schemas.json (çıktı dizinine kopyalanır;
// koşuda LLM YOK). Bozuk artefakt FIRLATIR → açılış DURUR (sessiz yarım-şema yasak). Tek-atımlık
// hosted service (BookTypeSeeder'ın halefi; Marten şema-apply sonrası koşar). Wolverine keşfiyle İLGİSİZ.
public sealed class ProductTypeSeeder(IDocumentStore store, ILogger<ProductTypeSeeder> logger) : IHostedService
{
    internal const string ArtifactFileName = "product-type-schemas.json";

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Domains", "ProductTypes", ArtifactFileName);
        var seed = SchemaSeedData.Parse(await File.ReadAllTextAsync(path, cancellationToken));

        await using var session = store.LightweightSession();
        var existing = (await session.Query<ProductType>().ToListAsync(cancellationToken))
            .Select(t => t.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var seeded = 0;
        foreach (var typeSeed in seed.Types.Where(t => !existing.Contains(t.Name)))
        {
            session.Store(SchemaSeedData.BuildType(typeSeed)); // bozuk artefakt burada fırlatır
            seeded++;
        }

        if (seeded > 0)
        {
            await session.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Tip şemaları tohumlandı: {Seeded} yeni (artefakt v{Version}, toplam {Total})",
                seeded, seed.Version, seed.Types.Count);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
