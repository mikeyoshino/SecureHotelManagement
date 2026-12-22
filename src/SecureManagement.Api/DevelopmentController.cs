using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureManagement.Identity.Persistence;
using SecureManagement.Rooms.Persistence;

namespace SecureManagement.Api;

[ApiController]
public sealed class DevelopmentController(StaffDbContext staff, RoomsDbContext rooms, IHostEnvironment environment)
    : ControllerBase
{
    [HttpGet("development/test-database")]
    public IActionResult Check() => environment.IsDevelopment()
        && staff.Database.GetDbConnection().Database == "hotel_test"
        && rooms.Database.GetDbConnection().Database == "hotel_test"
            ? Ok("hotel_test") : NotFound();
}
