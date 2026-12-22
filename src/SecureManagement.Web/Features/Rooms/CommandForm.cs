using System.Text.Json;
using SecureManagement.Contracts.Rooms;

namespace SecureManagement.Web.Features.Rooms;

public sealed class CommandForm
{
    private string? previous;
    private Guid id;
    public WriteStamp Stamp(object payload,RoomVersion[] rooms,long revision)
    {
        var key=JsonSerializer.Serialize(new {payload, rooms, revision});
        if(previous!=key) { previous=key; id=Guid.NewGuid(); }
        return new(id,rooms,revision);
    }
}
public static class BoardRefresh
{
    public static readonly TimeSpan Interval=TimeSpan.FromSeconds(5);

    public static async Task<RoomDrawer> RevalidateAsync(Func<Task<RoomDrawer>> fetch, Action discard)
    {
        try { return await fetch(); }
        catch { discard(); throw; }
    }
}
