namespace SecureManagement.Rooms.Domain;

public interface IHotelItem
{
    Guid Id { get; }
    Guid TenantId { get; }
}

public sealed class Building : IHotelItem
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid TenantId { get; init; }
    public string Name { get; set; } = "";
    public int Order { get; set; }
}
public sealed class Floor : IHotelItem
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid TenantId { get; init; }
    public Guid BuildingId { get; set; }
    public string Name { get; set; } = "";
    public int Order { get; set; }
}
public sealed class Amenity : IHotelItem
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid TenantId { get; init; }
    public string Name { get; set; } = "";
}
public sealed class RoomType : IHotelItem
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid TenantId { get; init; }
    public string Name { get; set; } = "";
    public string Beds { get; set; } = "";
    public int Adults { get; set; }
    public int Children { get; set; }
    public decimal Rate { get; set; }
    public Guid[] Amenities { get; set; } = [];
}
public sealed class HotelSettings : IHotelItem
{
    public Guid Id { get; init; }
    public Guid TenantId { get; init; }
    public long Revision { get; set; }
    public string Zone { get; set; } = "Asia/Bangkok";
    public TimeOnly Checkout { get; set; } = new(12, 0);
    public string Currency { get; set; } = "THB";
}
public sealed record RoomLink(Guid Id, Guid TenantId, Guid First, Guid Second) : IHotelItem;
public sealed record CommandReceipt(Guid Id, Guid TenantId, Guid Actor, Guid RequestId, string Digest, string Result) : IHotelItem;
public sealed record Transition(Guid Id, Guid TenantId, Guid Actor, Guid RequestId, Guid Resource,
    DateTimeOffset At, string Action, string Before, string After, string Correlation) : IHotelItem;
