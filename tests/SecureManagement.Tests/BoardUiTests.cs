using SecureManagement.Contracts.Rooms;
using SecureManagement.Web.Features.Rooms;

public class BoardUiTests
{
    [Fact]
    public async Task Table_uses_the_reference_room_columns_and_keeps_a_keyboard_detail_button()
    {
        var room = new BoardRow { Number = "001A", Adults = 2, Children = 1, Active = true, Configured = true, Ready = true };
        var text = await ComponentHtml.Render<RoomTable>(new() { ["Rows"] = new[] { room } });
        Assert.Contains("#001A", text);
        Assert.Contains("3 คน", text);
        Assert.Contains("ไม่มีผู้เข้าพัก", text);
        Assert.Contains("ดูห้อง 001A", text);
        Assert.Contains("พร้อมเข้าพัก", text);
    }

    [Fact]
    public async Task Occupied_clean_is_never_presented_as_ready()
    {
        var text = await ComponentHtml.Render<RoomStatus>(new()
        {
            ["Row"] = new BoardRow { Active = true, Configured = true, Occupied = true, Cleaning = "Clean" }
        });
        Assert.Contains("มีผู้พัก", text);
        Assert.Contains("สะอาด", text);
        Assert.DoesNotContain("พร้อมเข้า", text);
    }
    [Fact]
    public async Task Failed_revalidation_discards_previous_drawer()
    {
        var visible = true;
        await Assert.ThrowsAsync<HttpRequestException>(() => BoardRefresh.RevalidateAsync(
            () => Task.FromException<RoomDrawer>(new HttpRequestException()), () => visible = false));
        Assert.False(visible);
    }
    [Fact]
    public void Uncertain_retry_preserves_id_but_edit_changes_it()
    {
        var form = new CommandForm();
        var id = form.Stamp("save", [], 0).RequestId;
        Assert.Equal(id, form.Stamp("save", [], 0).RequestId);
        Assert.NotEqual(id, form.Stamp("changed", [], 0).RequestId);
        Assert.Equal(TimeSpan.FromSeconds(5), BoardRefresh.Interval);
    }
}
