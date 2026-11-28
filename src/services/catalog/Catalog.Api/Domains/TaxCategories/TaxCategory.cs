namespace Catalog.Api.Domains.TaxCategories;

/// <summary>Vergi kategorisi (031 — lab portu). Ör. "KDV %20". Oran hesabı bu modelde değil;
/// yalnız kategori kimliği. Tüketicisi sonraki dilim (checkout/fatura).</summary>
public class TaxCategory : AggregateRoot
{
    public string Name { get; private set; } = default!;
    public int DisplayOrder { get; private set; }

    private TaxCategory() { }

    /// <summary>Vergi kategorisi oluşturur. Ad boş → Error.</summary>
    public static ResultDomain<TaxCategory> Create(string name, int displayOrder = 0)
    {
        if (string.IsNullOrWhiteSpace(name))
            return ResultDomain<TaxCategory>.Error(new MessageItem
            { Property = nameof(Name), Code = CatalogResourceConstants.TAX_CATEGORY_NAME_REQUIRED });
        return ResultDomain<TaxCategory>.Ok(new TaxCategory { Name = name.Trim(), DisplayOrder = displayOrder });
    }

    /// <summary>Yeniden adlandırır. Ad boş → Error.</summary>
    public ResultDomain Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return ResultDomain.Error(new MessageItem
            { Property = nameof(Name), Code = CatalogResourceConstants.TAX_CATEGORY_NAME_REQUIRED });
        Name = name.Trim();
        UpdatedTime = DateTime.UtcNow;
        return ResultDomain.Ok();
    }
}
