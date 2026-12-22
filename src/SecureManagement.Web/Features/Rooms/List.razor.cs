using Microsoft.AspNetCore.Components;
using SecureManagement.Web.Components;
using Microsoft.JSInterop;
using SecureManagement.Contracts.Rooms;
using System.Net;
using static SecureManagement.Contracts.Rooms.StaffPermissions;

namespace SecureManagement.Web.Features.Rooms;

public partial class List
{
    [Parameter] public Guid InitialId { get; set; }
    [Parameter] public bool CreateNew { get; set; }
    private BoardFilter applied = new() { Status = "All" }, draft = new() { Status = "All" };
    private BoardResponse? board;
    private RoomDrawer? drawer;
    private SetupResponse? setup;
    private sealed record PanelTarget(string? Section, Guid? Id);
    private PanelTarget? panel;
    private AppModal? roomModal, filterModal;
    private CancellationTokenSource? panelLoad;
    private string? error, notice, loadError;
    private bool busy, stale, filtersOpen;
    private string PanelTitle => panel?.Section switch
    {
        null => drawer == null ? "รายละเอียดห้องพัก" : "ห้อง " + drawer.Room.Number,
        "Rooms" when panel.Id == Guid.Empty => "เพิ่มห้องพัก",
        var section => SetupMenu[section]
    };
    private BoardFilter criteria = new();
    private readonly CancellationTokenSource lifetime = new();
    private Task? polling;
    private bool Has(string role) => board?.Capabilities.Contains(role) == true;
    private static readonly Dictionary<string, string> SetupMenu = new()
    {
        ["Building"] = "อาคารและชั้น",
        ["Type"] = "ประเภทห้องพัก",
        ["Rooms"] = "จัดการห้องพัก",
        ["Amenity"] = "สิ่งอำนวยความสะดวก",
        ["Policy"] = "นโยบายตรวจห้อง"
    };
    private static readonly Dictionary<string, string> Filters = new()
    {
        ["All"] = "ทุกสถานะ",
        ["Ready"] = "พร้อมเข้า",
        ["Occupied"] = "มีผู้พัก",
        ["Waiting"] = "รอทำ",
        ["InProgress"] = "รอทำ / กำลังทำ",
        ["Cleaning"] = "กำลังทำ",
        ["PendingInspection"] = "รอตรวจ",
        ["Clean"] = "สะอาด",
        ["Rework"] = "ส่งกลับแก้",
        ["OOS"] = "OOS",
        ["OOO"] = "OOO",
        ["Overdue"] = "เกินกำหนด",
        ["Inactive"] = "เลิกใช้",
        ["Incomplete"] = "ตั้งค่าไม่ครบ"
    };
    private IEnumerable<(string? Key, string Name)> Menus()
    {
        if (!Has(Assigned)) yield return (null, "แผนผังสถานะห้อง");
        if (Has(Assign)) yield return ("Assign", "จัดงานแม่บ้าน");
        if (Has(Work)) yield return ("Mine", "งานของฉัน");
        if (Has(Inspect)) yield return ("Inspect", "ตรวจรับห้อง");
    }
    protected override async Task OnInitializedAsync()
    {
        await Refresh();
        if (board == null) return;
        if (CreateNew) await NewRoom();
        else if (InitialId != default) await Open(InitialId);
    }
    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) polling = Poll();
    }
    private async Task Poll()
    {
        using var timer = new PeriodicTimer(BoardRefresh.Interval);
        try
        {
            while (await timer.WaitForNextTickAsync(lifetime.Token))
            {
                if (busy || panelLoad != null || roomModal?.Closing == true || board == null || !await JS.InvokeAsync<bool>("roomBoard.visible")) continue;
                await Run(async () =>
                {
                    var revision = await Api.RevisionAsync(lifetime.Token);
                    if (board != null && board.Revision != revision.Revision) await Read(true);
                }, true);
                StateHasChanged();
            }
        }
        catch (Exception e) when (e is OperationCanceledException or JSDisconnectedException or ObjectDisposedException) { }
    }
    private async Task Run(Func<Task> work, bool background = false)
    {
        if (busy || panelLoad != null || roomModal?.Closing == true) return;
        busy = true;
        if (!background) error = notice = null;
        try { await work(); }
        catch (HttpRequestException ex)
        {
            switch (ex.StatusCode)
            {
                case HttpStatusCode.Unauthorized:
                case HttpStatusCode.Forbidden:
                    AccessDenied(ex.StatusCode);
                    break;
                case HttpStatusCode.NotFound:
                    Clear(); error = "ไม่พบห้องหรือหมดสิทธิ์เข้าถึง"; break;
                case HttpStatusCode.Conflict:
                    stale = true; error = ex.Message; break;
                case HttpStatusCode.BadRequest: error = ex.Message; break;
                default: error = "ติดต่อบริการไม่ได้ กรุณาลองอีกครั้ง"; break;
            }
        }
        catch (OperationCanceledException) { error = "หมดเวลา กรุณาลองอีกครั้ง"; }
        finally { busy = false; }
    }
    private async Task Read(bool external = false)
    {
        var next = await Api.BoardAsync(applied, lifetime.Token);
        if (board != null && !board.Capabilities.Order().SequenceEqual(next.Capabilities.Order())) Clear();
        board = next;
        if (Has(Assigned)) applied.Queue = draft.Queue = "Mine";
        if (external && drawer != null)
        {
            var current = await BoardRefresh.RevalidateAsync(() => Api.DrawerAsync(drawer.Room.Id, lifetime.Token), Clear);
            if (current.Room != drawer.Room || current.Today != drawer.Today ||
                !current.Actions.SequenceEqual(drawer.Actions) ||
                !Enumerable.SequenceEqual(current.Reservations?.SelectMany(x => x.Group) ?? [], drawer.Reservations?.SelectMany(x => x.Group) ?? []))
            {
                if (roomModal != null && await roomModal.IsDirtyAsync()) stale = true;
                else drawer = current;
            }
        }
        if (external && setup != null) stale = true;
    }
    private Task Refresh() => Run(() => Read());
    private Task Go(int n) { applied.Page = n; return Refresh(); }
    private Task Layout(bool tiles) { applied.Tiles = draft.Tiles = tiles; return Go(1); }
    private Task Queue(string? queue) { applied.Queue = queue; return Reset(); }
    private Task Reset() { draft = new() { Status = "All", Queue = applied.Queue, Tiles = applied.Tiles }; return Apply(); }
    private void ClearFloor() => criteria.Floor = null;
    private Task Search(string search) { draft.Search = search; return Apply(); }
    private void OpenFilters()
    {
        criteria = draft with { };
        filtersOpen = true;
    }
    private async Task ApplyFilters() { await filterModal!.CloseAsync(); draft = criteria; await Apply(); }
    private async Task ClearFilters() { await filterModal!.CloseAsync(); await Reset(); }
    private Task Apply() { applied = draft with { Page = 1 }; return Refresh(); }
    private Task Status(string status) { draft.Status = status; return Apply(); }
    private Task Open(Guid id) => LoadPanel(new(null, id));
    private Task OpenSetup(string key, Guid? id = null) => LoadPanel(new(key, id));
    private Task EditRoom() => OpenSetup("Rooms", drawer!.Room.Id);
    private Task NewRoom() => OpenSetup("Rooms", Guid.Empty);
    private Task RetryPanel() => LoadPanel(panel!);

    private async Task LoadPanel(PanelTarget target)
    {
        if (busy || panelLoad != null || roomModal?.Closing == true) return;
        using var request = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
        panelLoad = request;
        panel = target;
        drawer = null;
        setup = null;
        error = notice = loadError = null;
        stale = false;
        try
        {
            if (target.Section == null)
            {
                var detail = await Api.DrawerAsync(target.Id!.Value, request.Token);
                if (!request.IsCancellationRequested) drawer = detail;
            }
            else
            {
                var data = await Api.SetupAsync(request.Token);
                if (!request.IsCancellationRequested) setup = data;
            }
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        catch (OperationCanceledException) { loadError = "หมดเวลา กรุณาลองอีกครั้ง"; }
        catch (HttpRequestException ex)
        {
            if (request.IsCancellationRequested) return;
            if (ex.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                AccessDenied(ex.StatusCode);
            else
                loadError = ex.StatusCode == HttpStatusCode.NotFound
                    ? "ไม่พบห้องหรือหมดสิทธิ์เข้าถึง" : "ติดต่อบริการไม่ได้ กรุณาลองอีกครั้ง";
        }
        finally
        {
            if (panelLoad == request) panelLoad = null;
        }
    }

    private void AccessDenied(HttpStatusCode? status)
    {
        Clear();
        board = null;
        filtersOpen = false;
        error = status == HttpStatusCode.Unauthorized ? "Session expired. Sign in again." : "ไม่มีสิทธิ์เข้าถึง กรุณาโหลดใหม่";
    }

    private Task Submit(IRoomWrite request) => Run(async () =>
    {
        if (stale) return;
        var result = await Api.SubmitAsync(request);
        await Read();
        if (setup != null)
        {
            panel = panel! with { Id = null };
            setup = await Api.SetupAsync();
        }
        else if (drawer != null)
        {
            if (Has(Assigned) && request is FinishCleaningRequest) await roomModal!.CloseAsync();
            else drawer = await Api.DrawerAsync(drawer.Room.Id);
        }
        notice = result.Notice ?? "บันทึกเรียบร้อยแล้ว";
        if (roomModal != null) await roomModal.MarkCleanAsync();
    });
    private void Clear()
    {
        panelLoad?.Cancel();
        panelLoad = null;
        panel = null;
        roomModal = null;
        drawer = null;
        setup = null;
        loadError = null;
        stale = false;
    }

    private void ClosePanel()
    {
        Clear();
        error = notice = null;
    }

    private async Task ReloadPanel()
    {
        if (panel == null || roomModal == null || !await roomModal.ConfirmDiscardAsync()) return;
        await roomModal.MarkCleanAsync();
        await Refresh();
        if (board != null && panel != null && error == null) await LoadPanel(panel);
    }

    public async ValueTask DisposeAsync()
    {
        await lifetime.CancelAsync();
        if (polling != null) await polling;
        lifetime.Dispose();
    }
}
