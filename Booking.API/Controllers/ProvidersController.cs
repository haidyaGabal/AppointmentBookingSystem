using Booking.API.Contracts;
using Booking.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Booking.API.Controllers;

[ApiController]
[Route("api/providers")]
public class ProvidersController(IProviderService providers) : ControllerBase
{
    // Stop (false) or resume (true) accepting bookings
    [HttpPut("{id:guid}/availability")]
    public async Task<IActionResult> SetAvailability(Guid id, SetAvailabilityBody body, CancellationToken ct)
    {
        await providers.SetAvailabilityAsync(id, body.IsAvailable, ct);
        return NoContent();
    }
}