using Microsoft.AspNetCore.Components;
using System.Net;

namespace SecureManagement.Web.Features.Rooms;

public abstract class RoomPage : ComponentBase
{
    [Inject] protected RoomsApiClient Api { get; set; } = null!;
    protected string? Error { get; private set; }
    protected bool Busy { get; private set; }

    protected async Task Load(Func<Task> action)
    {
        if (Busy) return;
        Busy = true;
        Error = null;
        try { await action(); }
        catch (TaskCanceledException) { Error = "The hotel service timed out. Try again."; }
        catch (HttpRequestException e)
        {
            Error = e.StatusCode switch
            {
                HttpStatusCode.Unauthorized => "Session expired. Sign in again.",
                HttpStatusCode.Forbidden => "Access denied. Contact your hotel manager.",
                HttpStatusCode.BadRequest => "Enter a valid room number of up to 32 characters.",
                HttpStatusCode.Conflict => "This room number is already in use.",
                HttpStatusCode.NotFound => "Room not found.",
                _ => "The hotel service is unavailable. Try again."
            };
        }
        finally { Busy = false; }
    }
}
