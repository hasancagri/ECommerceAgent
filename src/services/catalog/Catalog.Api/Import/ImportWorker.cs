using Catalog.Api.Domains.Products;
using Catalog.Api.Domains.ProductTypes;
using Catalog.Api.Domains.ProductVariants;
using ClosedXML.Excel;
using Wolverine.Marten;

namespace Catalog.Api.Import;

// 032: generik ürün import'u — config-gated tek-atımlık worker (R2 backfill deseni; Enabled=false →
// hiç koşmaz). Akış: xlsx satır → ImportRow (saf) → Simple/Grouped doğum (MEVCUT aggregate
// metotları — kural burada DEĞİL, İlke II) → ProductAdded (outbox'la atomik). İdempotent insert-only:
// Simple Gtin'le, Grouped Sku'yla yoklanır; kimlik setleri koşu başında TEK sorguyla belleğe (D3).
// 500'lük parti commit (D8). Eşleşmeyen facet ürünü DÜŞÜRMEZ — sayılır, koşu sonunda özet (FR-009).
// Hosted service sırası: Marten şema-apply → ProductTypeSeeder → BU (Program.cs kayıt sırası).
public sealed class ImportWorker(
    IDocumentStore store,
    IServiceScopeFactory scopeFactory, // IMartenOutbox SCOPED — singleton hosted-service'e direkt enjekte EDİLEMEZ (DI validation açılışta patlar)
    ImportOptions options,
    ILogger<ImportWorker> logger) : BackgroundService
{
    private const int BatchSize = 500;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        if (!options.Enabled)
            return;
        if (string.IsNullOrWhiteSpace(options.FilePath) || !File.Exists(options.FilePath))
        {
            logger.LogError("Import açık ama dosya yok: '{Path}'", options.FilePath);
            return;
        }

        // Tip şemaları (seeder az önce tohumladı) + artefakttan sourceKey→kanonik key haritası.
        var artifactPath = Path.Combine(AppContext.BaseDirectory, "Domains", "ProductTypes",
            ProductTypeSeeder.ArtifactFileName);
        var seed = SchemaSeedData.Parse(await File.ReadAllTextAsync(artifactPath, ct));
        Dictionary<string, ProductType> typesBySector;
        HashSet<string> knownGtins, knownSkus;
        await using (var q = store.QuerySession())
        {
            var all = await q.Query<ProductType>().ToListAsync(ct);
            typesBySector = seed.Types
                .Where(t => all.Any(p => p.Name == t.Name))
                .ToDictionary(t => t.Sector, t => all.First(p => p.Name == t.Name));

            var identities = await q.Query<Product>().Select(p => new { p.Gtin, p.Sku }).ToListAsync(ct);
            knownGtins = identities.Where(i => i.Gtin is not null).Select(i => i.Gtin!).ToHashSet();
            knownSkus = identities.Where(i => i.Sku is not null).Select(i => i.Sku!.Value).ToHashSet();
        }
        var sourceKeyMaps = seed.Types.ToDictionary(t => t.Sector, t => t.SourceKeyToCanonical);

        var s = new Counters();
        var rng = Random.Shared;

        using var workbook = new XLWorkbook(options.FilePath);
        var sheet = workbook.Worksheets.First();
        var header = sheet.Row(1).CellsUsed().ToDictionary(c => c.GetString(), c => c.Address.ColumnNumber);

        // TUZAK (canlıda ölçüldü): tek scoped IMartenOutbox'a parti sınırında yeni session Enroll
        // etmek YETMEZ — ilk SaveChanges'tan sonraki PublishAsync'ler SESSİZCE kaybolur (ilk koşuda
        // yalnız 500 ProductAdded çıktı). Parti başına YENİ scope + YENİ outbox şart.
        var scope = scopeFactory.CreateScope();
        var outbox = scope.ServiceProvider.GetRequiredService<IMartenOutbox>();
        var session = store.LightweightSession();
        outbox.Enroll(session);
        var inBatch = 0;
        try
        {
            foreach (var xlRow in sheet.RowsUsed().Skip(1))
            {
                ct.ThrowIfCancellationRequested();
                s.TotalRows++;

                var cells = header.ToDictionary(h => h.Key, h => CellText(xlRow.Cell(h.Value)));
                var row = ImportRow.Create(cells);
                if (row is null) { s.NamelessSkipped++; continue; }
                if (!typesBySector.TryGetValue(row.Sector, out var type)) { s.UnknownSector++; continue; }

                if (row.IsGrouped ? knownSkus.Contains(row.Gtin) : knownGtins.Contains(row.Gtin))
                { s.ExistingSkipped++; continue; }

                var born = row.IsGrouped
                    ? BirthGrouped(row, type, session, rng, s)
                    : BirthSimple(row, type, s);
                if (born is null) { s.FailedRows++; continue; }

                ApplyFacets(born, row, type, sourceKeyMaps[row.Sector], s);
                born.SetPopularity(row.Rating is { } r ? (int)Math.Round(r) : null,
                    row.FavoriteCount ?? 0, row.PurchaseCount ?? 0);

                session.Store(born);
                if (row.IsGrouped) knownSkus.Add(row.Gtin); else knownGtins.Add(row.Gtin);

                await outbox.PublishAsync(new IntegrationEvents.ProductAdded(
                    row.Gtin, born.Id, row.CoverUrl, row.ComputeInitialStock(rng)));

                if (++inBatch >= BatchSize)
                {
                    await session.SaveChangesAsync(ct);
                    await session.DisposeAsync();
                    scope.Dispose();
                    scope = scopeFactory.CreateScope();          // yeni scope → taze outbox (yukarıdaki tuzak)
                    outbox = scope.ServiceProvider.GetRequiredService<IMartenOutbox>();
                    session = store.LightweightSession();
                    outbox.Enroll(session);
                    inBatch = 0;
                    logger.LogInformation("Import ilerliyor: {Rows} satır işlendi ({Simple} Simple, {Grouped} Grouped)",
                        s.TotalRows, s.SimpleBorn, s.GroupedBorn);
                }
            }
            if (inBatch > 0)
                await session.SaveChangesAsync(ct);
        }
        finally
        {
            await session.DisposeAsync();
            scope.Dispose();
        }

        s.LogSummary(logger);
    }

    private Product? BirthSimple(ImportRow row, ProductType type, Counters s)
    {
        var created = Product.Create(row.Name, row.Gtin,
            row.Price is { } p ? Money.Create(p) : null, row.Description ?? "");
        if (!created.IsSuccess) return null;
        var product = created.Data!;
        var assigned = product.AssignType(type);
        if (!assigned.IsSuccess) return null;
        s.SimpleBorn++;
        if (row.HasSyntheticGtin) s.SyntheticGtin++;
        return product;
    }

    // Grouped: kabuk + varyantlar. TÜM varyantlar şema-dışı kalırsa Simple'a geri çekilme
    // (Grouped-0-varyant kalıcı-satılamaz olurdu — tasarım kararı). Varyant stoku ✓→20-50, ✗→0.
    private Product? BirthGrouped(ImportRow row, ProductType type, IDocumentSession session, Random rng, Counters s)
    {
        var axis = type.Attributes.FirstOrDefault(a => a.Role == AttributeRole.Variant);
        var (specs, broken) = VariantCellParser.Parse(row.VariantsCell);
        s.BrokenVariantPieces += broken;

        var shell = Product.CreateGrouped(row.Name);
        if (!shell.IsSuccess) return null;
        var product = shell.Data!;
        if (row.Description is not null) product.SetDescription(row.Description);
        var sku = Sku.Create(row.Gtin);
        if (sku is null || !product.SetSku(sku).IsSuccess || !product.AssignType(type).IsSuccess) return null;

        var variants = new List<ProductVariant>();
        if (axis is not null)
        {
            foreach (var spec in specs)
            {
                var comb = VariantCombination.Create(type, new[] { (axis.Key, spec.Value) });
                if (!comb.IsSuccess) { s.DroppedVariants++; continue; }
                var vSku = Sku.Create(spec.SellerSku) ?? Sku.Create($"{row.Gtin}-{spec.Value}")!;
                var variant = ProductVariant.Create(product.Id, vSku, comb.Data!,
                    spec.Price is { } vp and > 0 ? Money.Create(vp) : null,
                    spec.InStock ? rng.Next(20, 51) : 0);
                if (!variant.IsSuccess) { s.DroppedVariants++; continue; }
                variants.Add(variant.Data!);
            }
        }
        else
        {
            s.DroppedVariants += specs.Count; // tipin Variant ekseni yok (HOME/TOYS kararı)
        }

        if (variants.Count == 0)
        {
            s.SimpleFallback++;
            return BirthSimple(row, type, s); // Gtin kimliğiyle Simple doğar (satır fiyat/stoku)
        }

        foreach (var v in variants)
            session.Store(v);
        product.RecalculateSalableVariantCount(variants);
        s.GroupedBorn++;
        s.VariantsBorn += variants.Count;
        return product;
    }

    // Facet hunisi: ham key → kanonik key (artefakt sourceKey haritası) → SetFacetValue (Canonicalize
    // + alias aggregate'te). Çok-değerli alan ','-split (dil/ton/konu). Eşleşmeyen atla + say.
    private static void ApplyFacets(Product product, ImportRow row, ProductType type,
        IReadOnlyDictionary<string, string> sourceKeyMap, Counters s)
    {
        void Write(string key, string raw)
        {
            var def = type.Find(key);
            if (def is null) { s.CountUnmatched($"{type.Name}.{key}", raw); return; }
            var pieces = def.AllowsMultiple && raw.Contains(',')
                ? raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                : new[] { raw };
            foreach (var piece in pieces)
                if (!product.SetFacetValue(type, key, piece).IsSuccess)
                    s.CountUnmatched($"{type.Name}.{key}", piece);
        }

        foreach (var (rawKey, rawValue) in row.RawFacets)
        {
            if (!sourceKeyMap.TryGetValue(rawKey, out var canonicalKey))
            { s.CountUnmatched($"{type.Name}.<key:{rawKey}>", rawValue); continue; }
            Write(canonicalKey, rawValue);
        }
        if (row.Brand is not null) Write("marka", row.Brand);
        if (row.CategoryText is not null) Write("kategori", row.CategoryText);
    }

    private static string? CellText(IXLCell cell) =>
        cell.IsEmpty() ? null : cell.Value.ToString(); // InvariantGlobalization: sayı hep "." (010)

    private sealed class Counters
    {
        public int TotalRows, NamelessSkipped, UnknownSector, ExistingSkipped, FailedRows,
            SimpleBorn, GroupedBorn, VariantsBorn, SimpleFallback, DroppedVariants,
            BrokenVariantPieces, SyntheticGtin;
        private readonly Dictionary<string, int> _unmatched = new();
        private readonly Dictionary<string, string> _unmatchedSample = new();

        public void CountUnmatched(string key, string sample)
        {
            _unmatched[key] = _unmatched.GetValueOrDefault(key) + 1;
            _unmatchedSample.TryAdd(key, sample);
        }

        public void LogSummary(ILogger logger)
        {
            logger.LogInformation(
                "Import bitti: toplam={Total} · doğan Simple={Simple} Grouped={Grouped} varyant={Variants} · " +
                "atlanan mevcut={Existing} adsız={Nameless} sektörsüz={UnknownSector} hatalı={Failed} · " +
                "Simple-geri-çekilme={Fallback} düşen-varyant={DroppedVariants} bozuk-parça={Broken} sentetik-Gtin={Synthetic}",
                TotalRows, SimpleBorn, GroupedBorn, VariantsBorn, ExistingSkipped, NamelessSkipped,
                UnknownSector, FailedRows, SimpleFallback, DroppedVariants, BrokenVariantPieces, SyntheticGtin);
            foreach (var (key, count) in _unmatched.OrderByDescending(kv => kv.Value).Take(20))
                logger.LogInformation("  eşleşmeyen facet {Key}: {Count} (örn. '{Sample}')",
                    key, count, _unmatchedSample[key]);
        }
    }
}
