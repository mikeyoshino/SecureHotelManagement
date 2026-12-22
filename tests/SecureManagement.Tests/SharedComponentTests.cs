using Microsoft.AspNetCore.Components;
using SecureManagement.Web.Components;
using static ComponentHtml;

public class SharedComponentTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Sidebar_group_keeps_children_but_disables_them_while_collapsed(bool expanded)
    {
        var html = await Render<SidebarGroup>(new()
        {
            ["Id"] = "reports", ["Title"] = "Reports", ["Icon"] = "Settings", ["Expanded"] = expanded,
            ["ChildContent"] = (RenderFragment)(b => b.AddContent(0, "Daily report"))
        });
        Assert.Contains("aria-controls=\"reports\"", html);
        Assert.Contains("id=\"reports\"", html);
        Assert.Contains($"aria-expanded=\"{(expanded ? "true" : "false")}\"", html);
        Assert.Contains("Daily report", html);
        Assert.Equal(!expanded, html.Contains(" inert"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Search_has_a_label_value_and_either_a_shortcut_or_submit_button(bool header)
    {
        var html = await Render<AppSearch>(new()
        {
            ["Label"] = "Search staff", ["Placeholder"] = "Name", ["Value"] = "Sam",
            ["Id"] = "find", ["Shortcut"] = header ? "Ctrl K" : null
        });
        Assert.Contains("aria-label=\"Search staff\"", html);
        Assert.Contains("value=\"Sam\"", html);
        Assert.Contains("id=\"find\"", html);
        Assert.Equal(header, html.Contains("<kbd>Ctrl K</kbd>"));
        Assert.Equal(!header, html.Contains("type=\"submit\""));
    }

    [Fact]
    public async Task Pager_uses_its_page_size_and_limits_links_even_for_large_totals()
    {
        var html = await Render<AppPager>(new() { ["Page"] = 8, ["Total"] = int.MaxValue, ["PageSize"] = 10 });
        Assert.Contains("aria-current=\"page\">8</button>", html);
        Assert.Contains(">214748365</button>", html);
        Assert.Equal(2, html.Split('…').Length - 1);
        Assert.Equal(7, html.Split("<button").Length - 1);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    public async Task Single_page_disables_both_directions(int total)
    {
        var html = await Render<AppPager>(new() { ["Page"] = 1, ["Total"] = total, ["PageSize"] = 10 });
        Assert.Equal(2, html.Split(" disabled").Length - 1);
    }

    [Fact]
    public async Task Feedback_prefers_errors_then_notices_then_progress_and_hides_when_idle()
    {
        Assert.Equal("<p role=\"alert\">Failed</p>", await Render<AppFeedback>(new()
            { ["Error"] = "Failed", ["Message"] = "Done", ["Busy"] = true }));
        Assert.Equal("<p role=\"status\">Done</p>", await Render<AppFeedback>(new()
            { ["Message"] = "Done", ["Busy"] = true }));
        Assert.Contains("role=\"status\"", await Render<AppFeedback>(new() { ["Busy"] = true }));
        Assert.Empty(await Render<AppFeedback>(new()));
    }

    [Fact]
    public async Task Checkbox_list_marks_only_selected_options()
    {
        var html = await Render<CheckboxList<int>>(new()
        {
            ["Options"] = new[] { (1, "First"), (2, "Second") }, ["Selected"] = new[] { 2 }
        });
        Assert.Contains("First", html);
        Assert.Contains("Second", html);
        Assert.Single(html.Split(" checked").Skip(1));
        Assert.True(html.IndexOf("First") < html.IndexOf(" checked"));
    }
}
