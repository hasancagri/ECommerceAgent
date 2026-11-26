using Catalog.Api.Constants;
using Common;
using Common.Domains;
using Common.Results;

namespace Catalog.Api.Domains.Categories;

/// <summary>Kategori ağacı düğümü (030 lab portu — 021'de sökülen Category'nin ağaçlı dönüşü).
/// ParentCategoryId null = kök. Gezinme YÜZEYİ YOK (kuzey yıldızı: kullanıcı seçmez) — ağaç yalnız
/// iç/LLM etiketi.</summary>
/// <remarks>Aggregate-içi guard yalnız self-reference (ParentId == Id). Çapraz-düğüm döngü tespiti
/// (A→B→A) ağacın tamamını ister → domain-service işi, ihtiyaç doğunca.</remarks>
public class Category : AggregateRoot
{
    public string Name { get; private set; } = default!;
    public string Description { get; private set; } = string.Empty;
    public Guid? ParentCategoryId { get; private set; }
    public int DisplayOrder { get; private set; }

    private Category() { }

    // JasperFxIgnore: tek-parametreli statik Create evolver tuzağı (Author.cs emsali).
    /// <summary>Kategori oluşturur. Ad boş → Error.</summary>
    [JasperFx.Core.JasperFxIgnore]
    public static ResultDomain<Category> Create(string name, Guid? parentCategoryId = null, int displayOrder = 0)
    {
        if (string.IsNullOrWhiteSpace(name))
            return ResultDomain<Category>.Error(new MessageItem { Code = CatalogResourceConstants.CATEGORY_NAME_REQUIRED });
        return ResultDomain<Category>.Ok(new Category
        {
            Name = name.Trim(),
            ParentCategoryId = parentCategoryId,
            DisplayOrder = displayOrder
        });
    }

    /// <summary>Ebeveyn atar/kaldırır (null = kök). Kendine ebeveyn → Error.</summary>
    public ResultDomain SetParent(Guid? parentCategoryId)
    {
        if (parentCategoryId == Id)
            return ResultDomain.Error(new MessageItem { Code = CatalogResourceConstants.CATEGORY_SELF_PARENT });
        ParentCategoryId = parentCategoryId;
        UpdatedTime = DateTime.UtcNow;
        return ResultDomain.Ok();
    }
}
