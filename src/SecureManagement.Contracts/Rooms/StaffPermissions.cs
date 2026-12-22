namespace SecureManagement.Contracts.Rooms;

public enum HotelRole { Viewer, Manager, FrontDesk, Supervisor, Housekeeper, Maintenance }

public static class StaffPermissions
{
    public const string Board = "Rooms.Board", Assigned = "Rooms.Assigned", Guests = "Reservations.Guests",
        Setup = "Rooms.Setup", Assign = "Jobs.Assign", Work = "Jobs.Work", Inspect = "Jobs.Inspect",
        Report = "Repairs.Report", Repair = "Repairs.Manage", Cancel = "Reservations.Cancel";

    public static HashSet<string> For(HotelRole role) => role switch
    {
        HotelRole.Manager => [RoomPermissions.View, RoomPermissions.Create, Setup, Assign, Work, Inspect, Report, Repair, Guests, Cancel],
        HotelRole.Viewer => [RoomPermissions.View],
        HotelRole.FrontDesk => [RoomPermissions.View, Guests, Report],
        HotelRole.Supervisor => [RoomPermissions.View, Assign, Work, Inspect, Report],
        HotelRole.Housekeeper => [Assigned, Work, Report],
        HotelRole.Maintenance => [RoomPermissions.View, Report, Repair],
        _ => []
    };
    public static IEnumerable<string> Policies => Enum.GetValues<HotelRole>().SelectMany(For).Append(Board).Distinct();
    public static bool Allows(IReadOnlySet<string> grants, string permission) =>
        permission == Board ? grants.Contains(Assigned) || grants.Contains(RoomPermissions.View) : grants.Contains(permission);
}
