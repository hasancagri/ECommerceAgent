namespace Order.Api.Tests;

// Lab ShippingTests'in Shipment yarisi (031 portu) — davranis birebir.
public class ShipmentTests
{
    private static Shipment NewShipment() => Shipment.Create(Guid.NewGuid()).Data!;

    [Fact]
    public void Create_New_NotShipped()
    {
        var s = NewShipment();
        s.ShippedDateUtc.ShouldBeNull();
        s.DeliveredDateUtc.ShouldBeNull();
        s.Items.ShouldBeEmpty();
    }

    [Fact]
    public void AddItem_BeforeShip_Appends()
    {
        var s = NewShipment();
        s.AddItem(Guid.NewGuid(), 2).IsSuccess.ShouldBeTrue();
        s.Items.Count.ShouldBe(1);
    }

    [Fact]
    public void AddItem_NonPositiveQuantity_ReturnsError() =>
        NewShipment().AddItem(Guid.NewGuid(), 0).IsSuccess.ShouldBeFalse();

    [Fact]
    public void AddItem_AfterShipped_ReturnsError()
    {
        var s = NewShipment();
        s.AddItem(Guid.NewGuid(), 1);
        s.MarkShipped("TRK1", DateTime.UtcNow);
        s.AddItem(Guid.NewGuid(), 1).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void MarkShipped_Empty_ReturnsError() =>
        NewShipment().MarkShipped("TRK1", DateTime.UtcNow).IsSuccess.ShouldBeFalse();

    [Fact]
    public void MarkShipped_WithItems_SetsTrackingAndDate()
    {
        var s = NewShipment();
        s.AddItem(Guid.NewGuid(), 1);
        var at = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        s.MarkShipped("TRK1", at).IsSuccess.ShouldBeTrue();
        s.TrackingNumber.ShouldBe("TRK1");
        s.ShippedDateUtc.ShouldBe(at);
    }

    [Fact]
    public void MarkDelivered_BeforeShip_ReturnsError() =>
        NewShipment().MarkDelivered(DateTime.UtcNow).IsSuccess.ShouldBeFalse();

    [Fact]
    public void MarkDelivered_AfterShip_SetsDate()
    {
        var s = NewShipment();
        s.AddItem(Guid.NewGuid(), 1);
        var ship = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        s.MarkShipped("TRK1", ship);
        s.MarkDelivered(ship.AddDays(2)).IsSuccess.ShouldBeTrue();
        s.DeliveredDateUtc.ShouldBe(ship.AddDays(2));
    }
}
