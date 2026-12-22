using Microsoft.Playwright;
using System.Net.Http.Json;
using SecureManagement.Contracts.Rooms;
using SecureManagement.Identity;
using static Microsoft.Playwright.Assertions;

public class BrowserTests
{
    private static async Task SignInToBoard(IPage page, string name)
    {
        await page.GotoAsync(IdentityModule.Web);
        var signIn = page.GetByText("Staff sign in");
        await Expect(signIn).ToHaveCSSAsync("background-color", "rgb(21, 112, 239)");
        await signIn.ClickAsync();
        await page.GetByLabel("Username").FillAsync(name);
        await page.GetByLabel("Password").FillAsync(SignIn.Secret("Seed__" + name));
        await page.GetByRole(AriaRole.Button, new() { Name = "Sign in" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "แผนผังสถานะห้อง", Exact = true })).ToBeVisibleAsync();
    }

    [DatabaseFact]
    public async Task Collapsed_menus_skip_keyboard_focus_and_add_room_restores_it()
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync();
        var page = await browser.NewPageAsync();
        await SignInToBoard(page, "ManagerA");
        var menu = page.GetByRole(AriaRole.Navigation, new() { Name = "เมนูหลัก" });
        var rooms = menu.GetByRole(AriaRole.Button, new() { Name = "ห้องพักและแม่บ้าน" });
        var settings = menu.GetByRole(AriaRole.Button, new() { Name = "ตั้งค่าห้องพัก" });
        await rooms.ClickAsync();
        await Expect(rooms).ToHaveAttributeAsync("aria-expanded", "false");
        await page.Keyboard.PressAsync("Tab");
        await Expect(settings).ToBeFocusedAsync();
        await settings.PressAsync("Enter");
        await Expect(settings).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(menu.GetByRole(AriaRole.Button, new() { Name = "จัดการห้องพัก" })).ToBeVisibleAsync();

        var add = page.GetByRole(AriaRole.Button, new() { Name = "เพิ่มห้อง", Exact = true });
        var table = page.GetByRole(AriaRole.Table);
        var before = await table.BoundingBoxAsync();
        await add.ClickAsync();
        var dialog = page.GetByRole(AriaRole.Dialog);
        await Expect(dialog).ToHaveAccessibleNameAsync("เพิ่มห้องพัก");
        await Expect(dialog.GetByLabel("เลขห้อง", new() { Exact = true })).ToBeVisibleAsync();
        var behind = await page.Locator(".table-wrap table").BoundingBoxAsync();
        Assert.Equal(before!.Y, behind!.Y);
        await page.Keyboard.PressAsync("Escape");
        await Expect(dialog).ToHaveCountAsync(0);
        await Expect(add).ToBeFocusedAsync();
    }

    [DatabaseFact]
    public async Task Hotels_have_separate_rooms_and_logout_invalidates_open_tabs()
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync();
        var headers = new System.Collections.Concurrent.ConcurrentBag<string>();
        async Task<IPage> Login(string name)
        {
            var context = await browser.NewContextAsync();
            var page = await context.NewPageAsync();
            page.Request += (_, request) =>
            {
                if (request.Headers.ContainsKey("authorization")) headers.Add(request.Url);
            };
            await SignInToBoard(page, name);
            return page;
        }
        var a = await Login("ManagerA");
        var number = Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();
        using var manager = await SignIn.As("ManagerA");
        var result = await manager.Client.PostAsJsonAsync(CreateRoomRequest.Route,new CreateRoomRequest(number));
        result.EnsureSuccessStatusCode();
        async Task Search(IPage page)
        {
            await page.GetByPlaceholder("ค้นหาห้อง", new() { Exact=true }).FillAsync(number);
            await page.GetByRole(AriaRole.Button,new(){ Name="ค้นหา",Exact=true }).ClickAsync();
            await Expect(page.GetByText("พบ 1 ห้อง",new(){Exact=true})).ToBeVisibleAsync();
        }
        await Search(a);
        await a.GetByRole(AriaRole.Button,new(){Name="ดูห้อง "+number}).ClickAsync();
        await Expect(a.GetByRole(AriaRole.Dialog)).ToBeVisibleAsync();
        await a.Keyboard.PressAsync("Escape");
        await Expect(a.GetByRole(AriaRole.Dialog)).ToHaveCountAsync(0);
        await Expect(a.GetByRole(AriaRole.Button,new(){Name="ดูห้อง "+number})).ToBeFocusedAsync();
        var b = await Login("ManagerB");
        await b.GetByPlaceholder("ค้นหาห้อง", new() { Exact=true }).FillAsync(number);
        await b.GetByRole(AriaRole.Button,new(){Name="ค้นหา",Exact=true}).ClickAsync();
        await Expect(b.GetByText("พบ 0 ห้อง",new(){Exact=true})).ToBeVisibleAsync();
        await Expect(b.GetByText("#"+number)).ToHaveCountAsync(0);
        var viewer = await Login("Viewer");
        await Search(viewer);
        await Expect(viewer.GetByText("เพิ่มห้อง")).ToHaveCountAsync(0);
        await Expect(viewer.GetByText("#"+number)).ToBeVisibleAsync();
        var other = await a.Context.NewPageAsync();
        await other.GotoAsync(IdentityModule.Web);
        await Search(other);
        await Expect(other.GetByText("#"+number)).ToBeVisibleAsync();
        await a.GetByRole(AriaRole.Button, new() { Name = "Sign out" }).ClickAsync();
        await a.GetByText("Sign out of this device").ClickAsync();
        await Expect(a.GetByText("Staff sign in")).ToBeVisibleAsync();
        if (await other.GetByLabel("Refresh").IsVisibleAsync()) await other.GetByLabel("Refresh").ClickAsync();
        await Expect(other.GetByText("Session expired. Sign in again.")).ToBeVisibleAsync();
        Assert.Empty(headers);
    }
}
