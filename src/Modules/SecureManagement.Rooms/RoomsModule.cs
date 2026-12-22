using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SecureManagement.Rooms.Features.CreateRoom;
using SecureManagement.Rooms.Persistence;
using SecureManagement.SharedKernel.Tenancy;

namespace SecureManagement.Rooms;

public static class RoomsModule
{
    public static void AddRooms(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<CreateRoomValidator>();
        services.AddScoped<ITenantStore>(sp => sp.GetRequiredService<RoomsDbContext>());
    }
}
