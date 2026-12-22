using SecureManagement.Contracts.Rooms;
using SecureManagement.Api.Features.Rooms;
public class BoardTests
{
    [Fact]
    public void Counts_precede_status_and_table_pages_are_eight()
    {
        var rows = Enumerable.Range(1, 9).Select(i => new BoardRow { Number = i.ToString(), Ready = i < 3 }).ToArray();
        var filtered = BoardReader.Page(rows, new BoardFilter { Status = "Ready" });
        Assert.Equal(9, filtered.Counts.All);
        Assert.Equal(2, filtered.Total);
        Assert.Equal(8, BoardReader.Page(rows, new()).Rows.Length);
        Assert.Single(BoardReader.Page(rows, new() { Page = 2 }).Rows);
        Assert.Equal("api/rooms/board", GetBoardRequest.Route);
    }
}
