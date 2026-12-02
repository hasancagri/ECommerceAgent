namespace Stock.Api.Domains.Warehouses;

/// <summary>
/// Depo — Stock BC'nin fiziki lokasyon kaydı (031, CatalogDomainLab portu). Yalnız adla doğar;
/// ad zorunlu ve kırpılarak (trim) saklanır. Rezervasyon/raf/adres kavramı YOK — sonraki dilimler.
/// </summary>
public class Warehouse : AggregateRoot
{
    public string Name { get; private set; } = default!;

    private Warehouse()
    {
    }

    // JasperFxIgnore: tek parametreli statik Create, Marten event-sourcing evolver konvansiyonuyla
    // çakışır (ProductType.cs'teki bilinen tuzak); bu domain fabrikasıdır, projection değil.
    /// <summary>Depo kaydı açar. Guard: ad boş/whitespace olamaz; ad kırpılarak saklanır.</summary>
    [JasperFx.Core.JasperFxIgnore]
    public static ResultDomain<Warehouse> Create(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return ResultDomain<Warehouse>.Error(new MessageItem
            { Property = nameof(Name), Code = StockResourceConstants.WAREHOUSE_NAME_REQUIRED });

        return ResultDomain<Warehouse>.Ok(new Warehouse
        {
            Name = name.Trim(),
        });
    }
}
