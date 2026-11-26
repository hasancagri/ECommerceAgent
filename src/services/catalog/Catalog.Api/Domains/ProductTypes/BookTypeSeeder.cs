namespace Catalog.Api.Domains.ProductTypes;

// 030: BOOK tip şeması açılış tohumu — İDEMPOTENT ("BOOK var mı? yoksa kur"; varsa DOKUNMA — şema
// evrimi bu dilim dışı). Tek-atımlık hosted service (identity-admin seed deseni); Marten şema-apply
// sonrası koşar (AddCatalogMarten hosted service sırası). Wolverine keşfiyle İLGİSİZ.
public sealed class BookTypeSeeder(IDocumentStore store, ILogger<BookTypeSeeder> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var session = store.LightweightSession();
        var exists = await session.Query<ProductType>()
            .AnyAsync(t => t.Name == BookTypeSeedData.TypeName, cancellationToken);
        if (exists)
            return;

        session.Store(BookTypeSeedData.Build());
        await session.SaveChangesAsync(cancellationToken);
        logger.LogInformation("BOOK tip şeması tohumlandı (98 taksonomi değeri + takma-adlar)");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
