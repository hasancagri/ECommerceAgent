namespace Order.Api.Domains.ShippingMethods;

/// <summary>Kargo yöntemi (031, CatalogDomainLab portu; nop ShippingMethod damıtımı). Ör. "Standart", "Hızlı".</summary>
public class ShippingMethod : AggregateRoot
{
    public string Name { get; private set; } = default!;
    public string Description { get; private set; } = string.Empty;
    public int DisplayOrder { get; private set; }

    private ShippingMethod() { }

    /// <summary>Kargo yöntemi oluşturur. Ad boş/whitespace ise Error; ad kırpılarak saklanır.</summary>
    public static ResultDomain<ShippingMethod> Create(string name, string description = "", int displayOrder = 0)
    {
        if (string.IsNullOrWhiteSpace(name))
            return ResultDomain<ShippingMethod>.Error(new MessageItem { Code = OrderResourceConstants.SHIPPING_METHOD_NAME_REQUIRED });
        return ResultDomain<ShippingMethod>.Ok(new ShippingMethod
        {
            Name = name.Trim(), Description = description, DisplayOrder = displayOrder
        });
    }
}
