using SecureManagement.Rooms.Domain;
using SecureManagement.Rooms.Features.CreateRoom;
using SecureManagement.Contracts.Rooms;
using SecureManagement.Rooms.Controllers;
using Microsoft.AspNetCore.Mvc.Routing;

public class RoomTests
{
    [Theory]
    [InlineData(" 101a ", "101A")]
    [InlineData("001", "001")]
    [InlineData("12345678901234567890123456789012","12345678901234567890123456789012")]
    public void Canonical_numbers_keep_leading_zeros(string input, string expected)
    {
        var hotel = Guid.NewGuid();
        var room = Room.Create(hotel, input);
        Assert.Equal(expected, room.Number);
        Assert.Equal(hotel, room.TenantId);
        Assert.True(new CreateRoomValidator().Validate(new CreateRoomCommand(input)).IsValid);
    }

    [Theory]
    [InlineData(" ")]
    [InlineData("123456789012345678901234567890123")]
    [InlineData("12\0a")]
    public void Bad_numbers_never_reach_storage(string input)
    {
        Assert.False(new CreateRoomValidator().Validate(new CreateRoomCommand(input)).IsValid);
        Assert.Throws<ArgumentException>(() => Room.Create(Guid.NewGuid(), input));
    }

    [Fact]
    public void Controller_uses_the_shared_detail_route()
    {
        var method = typeof(RoomsController).GetMethod(nameof(RoomsController.Get))!;
        var get = Assert.Single(method.GetCustomAttributes(false).OfType<HttpMethodAttribute>());
        Assert.Equal(GetRoomRequest.Route, get.Template);
        Assert.Equal("GET", Assert.Single(get.HttpMethods));
    }
}
