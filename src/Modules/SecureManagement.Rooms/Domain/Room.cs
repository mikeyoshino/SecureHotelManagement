using SecureManagement.Contracts.Rooms;
using SecureManagement.SharedKernel.Tenancy;

namespace SecureManagement.Rooms.Domain;

public sealed class Room
{
    private Room() { }
    public Guid? FloorId { get; private set; }
    public Guid? TypeId { get; private set; }
    public bool Configured => FloorId.HasValue && TypeId.HasValue;
    public bool Active { get; set; } = true;
    public int? Adults { get; set; }
    public int? Children { get; set; }
    public decimal? Rate { get; set; }
    public Guid[]? Amenities { get; set; }
    public bool Accessible { get; set; }
    public bool Smoking { get; set; }
    public string Notes { get; set; } = "";
    public long Version { get; private set; }

    public void Advance(long expected)
    {
        OperationFailure.Require(expected == Version, "ข้อมูลห้องเปลี่ยนแล้ว กรุณาตรวจสอบอีกครั้ง");
        Version++;
    }

    public Capacity Effective(RoomType type) => new(Adults ?? type.Adults, Children ?? type.Children,
        Rate ?? type.Rate, Amenities ?? type.Amenities);

    public void Configure(RoomInput input)
    {
        Number = Create(TenantId, input.Number).Number;
        FloorId = input.FloorId;
        TypeId = input.TypeId;
        Adults = input.Adults;
        Children = input.Children;
        Rate = input.Rate;
        Amenities = input.Amenities;
        Accessible = input.Accessible;
        Smoking = input.Smoking;
        Notes = input.Notes.Trim();
        Active = input.Active;
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public string Number { get; private set; } = "";

    public static string Normalize(string? value) => value?.Trim().ToUpperInvariant() ?? "";

    public static Room Create(Guid hotel, string number)
    {
        var normalized = Normalize(number);
        if (hotel == Guid.Empty || normalized.Length is < 1 or > 32 || normalized.Any(char.IsControl))
            throw new ArgumentException("Invalid hotel or room number.");
        return new Room { Id = Guid.NewGuid(), TenantId = hotel, Number = normalized };
    }
}
