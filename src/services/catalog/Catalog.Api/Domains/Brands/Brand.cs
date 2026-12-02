using Catalog.Api.Constants;
using Common;
using Common.Domains;
using Common.Results;

namespace Catalog.Api.Domains.Brands;

/// <summary>Ürün markası/üreticisi (030 lab portu; nop Manufacturer damıtımı). Publisher'ın generik
/// halefi — satan taraf DEĞİL, üreten/markalayan taraf. Kitapta yayınevi ayrıca BOOK facet'inde de
/// yaşayabilir; Brand ataması opsiyoneldir.</summary>
public class Brand : AggregateRoot
{
    public string Name { get; private set; } = default!;
    public string Description { get; private set; } = string.Empty;

    private Brand() { }

    // JasperFxIgnore: tek-parametreli statik Create evolver tuzağı (Author.cs emsali).
    /// <summary>Marka oluşturur. Ad boş/whitespace ise Error.</summary>
    [JasperFx.Core.JasperFxIgnore]
    public static ResultDomain<Brand> Create(string name, string description = "")
    {
        if (string.IsNullOrWhiteSpace(name))
            return ResultDomain<Brand>.Error(new MessageItem { Code = CatalogResourceConstants.BRAND_NAME_REQUIRED });
        return ResultDomain<Brand>.Ok(new Brand { Name = name.Trim(), Description = description });
    }

    /// <summary>Marka adını değiştirir. Boş/whitespace ise Error, ad korunur.</summary>
    public ResultDomain Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return ResultDomain.Error(new MessageItem { Code = CatalogResourceConstants.BRAND_NAME_REQUIRED });
        Name = name.Trim();
        UpdatedTime = DateTime.UtcNow;
        return ResultDomain.Ok();
    }
}
