namespace Order.Api.Domains.Shipments;

/// <summary>Sevkiyat kalemi — Shipment aggregate'inin iç child entity'si (nop ShipmentItem damıtımı).</summary>
public class ShipmentItem
{
    public Guid Id { get; private set; }
    public Guid OrderItemId { get; private set; }
    public int Quantity { get; private set; }

    private ShipmentItem() { }

    internal static ShipmentItem Create(Guid orderItemId, int quantity) =>
        new() { Id = Guid.NewGuid(), OrderItemId = orderItemId, Quantity = quantity };
}

/// <summary>Sevkiyat aggregate'i (031, CatalogDomainLab portu; nop Shipment damıtımı). Bir siparişin
/// kalemleri; kalem eklemek yalnız gönderimden önce. Yaşam döngüsü tarih-güdümlü:
/// ShippedDateUtc null = gönderilmedi, DeliveredDateUtc = teslim.</summary>
public class Shipment : AggregateRoot
{
    private readonly List<ShipmentItem> _items = new();

    public Guid OrderId { get; private set; }
    public string? TrackingNumber { get; private set; }
    public DateTime? ShippedDateUtc { get; private set; }
    public DateTime? DeliveredDateUtc { get; private set; }
    public IReadOnlyList<ShipmentItem> Items => _items;

    private Shipment() { }

    // JasperFxIgnore: tek-parametreli statik Create evolver tuzağı (Catalog Brand.cs emsali).
    /// <summary>Verilen sipariş için boş sevkiyat oluşturur.</summary>
    [JasperFx.Core.JasperFxIgnore]
    public static ResultDomain<Shipment> Create(Guid orderId) =>
        ResultDomain<Shipment>.Ok(new Shipment { OrderId = orderId });

    /// <summary>Kalem ekler. Gönderildikten sonra Error; adet ≤ 0 → Error.</summary>
    public ResultDomain AddItem(Guid orderItemId, int quantity)
    {
        if (ShippedDateUtc.HasValue)
            return ResultDomain.Error(new MessageItem { Code = OrderResourceConstants.SHIPMENT_ALREADY_SHIPPED });
        if (quantity <= 0)
            return ResultDomain.Error(new MessageItem { Code = OrderResourceConstants.SHIPMENT_QUANTITY_INVALID });
        _items.Add(ShipmentItem.Create(orderItemId, quantity));
        UpdatedTime = DateTime.UtcNow;
        return ResultDomain.Ok();
    }

    /// <summary>Gönderildi işaretler. Boş sevkiyat → Error; zaten gönderildiyse → Error.</summary>
    public ResultDomain MarkShipped(string trackingNumber, DateTime atUtc)
    {
        if (ShippedDateUtc.HasValue)
            return ResultDomain.Error(new MessageItem { Code = OrderResourceConstants.SHIPMENT_ALREADY_SHIPPED });
        if (_items.Count == 0)
            return ResultDomain.Error(new MessageItem { Code = OrderResourceConstants.SHIPMENT_EMPTY });
        TrackingNumber = trackingNumber;
        ShippedDateUtc = atUtc;
        UpdatedTime = DateTime.UtcNow;
        return ResultDomain.Ok();
    }

    /// <summary>Teslim edildi işaretler. Gönderilmeden teslim edilemez.</summary>
    public ResultDomain MarkDelivered(DateTime atUtc)
    {
        if (!ShippedDateUtc.HasValue)
            return ResultDomain.Error(new MessageItem { Code = OrderResourceConstants.SHIPMENT_NOT_SHIPPED });
        DeliveredDateUtc = atUtc;
        UpdatedTime = DateTime.UtcNow;
        return ResultDomain.Ok();
    }
}
