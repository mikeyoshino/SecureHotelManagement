using System.Net;
using Microsoft.Playwright;
using SecureManagement.Identity;
using static Microsoft.Playwright.Assertions;
using System.Net.Http.Json;
using SecureManagement.Contracts.Rooms;

public class RoomBoardLiveTests
{
    [DatabaseFact]
    public async Task Scope_revision_and_stale_write_survive_the_real_pipeline()
    {
        using var manager = await SignIn.As("ManagerA");
        using var viewer = await SignIn.As("Viewer");
        using var worker = await SignIn.As("Worker");
        using var other = await SignIn.As("ManagerB");
        var number = Guid.NewGuid().ToString("N")[..10].ToUpperInvariant();
        var hiddenBefore = await worker.Client.GetFromJsonAsync<RevisionResponse>(GetBoardRevisionRequest.Route);
        var created = await manager.Client.PostAsJsonAsync(CreateRoomRequest.Route, new CreateRoomRequest(number));
        created.EnsureSuccessStatusCode();
        var id = (await created.Content.ReadFromJsonAsync<RoomResponse>())!.Id;
        var detail = GetBoardRoomRequest.BuildRoute(id);
        Assert.Equal(HttpStatusCode.NotFound, (await worker.Client.GetAsync(detail)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await worker.Client.GetAsync(GetRoomRequest.BuildRoute(id))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.Client.GetAsync(detail)).StatusCode);
        Assert.Equal(hiddenBefore, await worker.Client.GetFromJsonAsync<RevisionResponse>(GetBoardRevisionRequest.Route));
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.Client.GetAsync(GetSetupRequest.Route)).StatusCode);
        Assert.DoesNotContain("reservations", await viewer.Client.GetStringAsync(detail), StringComparison.OrdinalIgnoreCase);
        async Task<Guid> Post<T>(string route, Func<SetupResponse, T> make)
        {
            var setup = await manager.Client.GetFromJsonAsync<SetupResponse>(GetSetupRequest.Route);
            var result = await manager.Client.PostAsJsonAsync(route, make(setup!));
            result.EnsureSuccessStatusCode();
            return (await result.Content.ReadFromJsonAsync<MutationResult>())!.ResourceId;
        }
        WriteStamp Stamp(SetupResponse s) => new(Guid.NewGuid(), s.Data.Versions, s.Data.Revision);
        var b = await Post(SaveBuildingRequest.Route, s => new SaveBuildingRequest(default, Stamp(s), new() { Name = number }));
        var f = await Post(SaveFloorRequest.Route, s => new SaveFloorRequest(default, Stamp(s), new() { Name = "F", BuildingId = b }));
        var t = await Post(SaveRoomTypeRequest.Route, s => new SaveRoomTypeRequest(default, Stamp(s), new() { Name = number, Beds = "King", Rate = 1800m }));
        await Post(SaveRoomRequest.Route, s => new SaveRoomRequest(id, Stamp(s), new() { Id = id, Number = number, FloorId = f, TypeId = t }));
        var current = (await manager.Client.GetFromJsonAsync<RoomDrawer>(detail))!;
        var workerId = current.Workers.Single(w => w.Name == "Worker").Id;
        var input = new AssignWorkerRequest(id, new(Guid.NewGuid(), [new(id, current.Room.Version)]), new() { Worker = workerId });
        var first = await manager.Client.PostAsJsonAsync(AssignWorkerRequest.Route, input);
        first.EnsureSuccessStatusCode();
        var retry = await manager.Client.PostAsJsonAsync(AssignWorkerRequest.Route, input);
        retry.EnsureSuccessStatusCode();
        Assert.Equal((await first.Content.ReadFromJsonAsync<MutationResult>())!.ResourceId,
            (await retry.Content.ReadFromJsonAsync<MutationResult>())!.ResourceId);
        Assert.NotEqual(hiddenBefore, await worker.Client.GetFromJsonAsync<RevisionResponse>(GetBoardRevisionRequest.Route));
        var mine = await worker.Client.GetFromJsonAsync<RoomDrawer>(detail);
        Assert.True(mine!.Room.Mine);
        var start = new StartCleaningRequest(id, new(Guid.NewGuid(), [new(id, mine.Room.Version)]), new());
        var results = await Task.WhenAll(worker.Client.PostAsJsonAsync(StartCleaningRequest.Route, start),
            worker.Client.PostAsJsonAsync(StartCleaningRequest.Route, start with { Stamp = start.Stamp with { RequestId = Guid.NewGuid() } }));
        Assert.Equal([200, 409], results.Select(r => (int)r.StatusCode).Order().ToArray());
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync();
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 390, Height = 844 } });
        await page.GotoAsync(IdentityModule.Web);
        await page.GetByText("Staff sign in").ClickAsync();
        await page.GetByLabel("Username").FillAsync("Worker");
        await page.GetByLabel("Password").FillAsync(SignIn.Secret("Seed__Worker"));
        await page.GetByRole(AriaRole.Button, new() { Name = "Sign in" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Heading,new(){ Name="งานของฉัน",Exact=true })).ToBeVisibleAsync();
        await page.GotoAsync($"{IdentityModule.Web}rooms/{id:D}");
        await Expect(page.GetByRole(AriaRole.Dialog)).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Dialog)).ToContainTextAsync(number);
        var latest = (await manager.Client.GetFromJsonAsync<RoomDrawer>(detail))!;
        var second = latest.Workers.Single(w => w.Name == "WorkerTwo").Id;
        var change = new AssignWorkerRequest(id, new(Guid.NewGuid(), [new(id, latest.Room.Version)]), new() { Worker = second, Confirm = true, Reason = "Shift change" });
        (await manager.Client.PostAsJsonAsync(AssignWorkerRequest.Route, change)).EnsureSuccessStatusCode();
        await Expect(page.GetByRole(AriaRole.Dialog)).ToHaveCountAsync(0,new(){Timeout=9000});
        await Expect(page.GetByText("#"+number)).ToHaveCountAsync(0);
        Assert.Equal(HttpStatusCode.NotFound, (await worker.Client.GetAsync(detail)).StatusCode);
        Assert.Equal(hiddenBefore, await worker.Client.GetFromJsonAsync<RevisionResponse>(GetBoardRevisionRequest.Route));
    }
}
