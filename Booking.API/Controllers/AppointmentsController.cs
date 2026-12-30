using Booking.API.Contracts;
using Booking.Application.DTOs;
using Booking.Application.Interfaces;
using Booking.Domain.Enums;
using Booking.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace Booking.API.Controllers;

[ApiController]
[Route("api/appointments")]
public class AppointmentsController(IAppointmentService service, IAppointmentQueries queries) : ControllerBase
{
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AppointmentDetailsDto>> GetById(Guid id, CancellationToken ct)
    {
        var appointment = await queries.GetByIdAsync(id, ct);
        return appointment is null ? NotFound() : Ok(appointment);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AppointmentDetailsDto>>> Search(
        Guid? providerId, Guid? customerId, DateTime? from, DateTime? to,
        AppointmentStatus? status, int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        var filter = new AppointmentSearch(
            providerId, customerId,
            from is null ? null : ToUtc(from.Value),
            to is null ? null : ToUtc(to.Value),
            status, page, pageSize);

        return Ok(await queries.SearchAsync(filter, ct));
    }

    [HttpPost]
    public async Task<IActionResult> Book(BookAppointmentBody body, CancellationToken ct)
    {
        var id = await service.BookAppointmentAsync(new BookAppointmentRequest(
            body.ProviderId, body.CustomerId,
            ToUtc(body.StartAt), ToUtc(body.EndAt),
            body.ServiceTitle, body.Notes), ct);

        return CreatedAtAction(nameof(GetById), new { id }, new { id });
    }

    [HttpPost("{id:guid}/confirm")]
    public async Task<IActionResult> Confirm(Guid id, ConfirmAppointmentBody body, CancellationToken ct)
    {
        await service.ConfirmAsync(id, body.ChangedByUserId, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/reschedule")]
    public async Task<IActionResult> Reschedule(Guid id, RescheduleAppointmentBody body, CancellationToken ct)
    {
        await service.RescheduleAsync(new RescheduleAppointmentRequest(
            id, ToUtc(body.NewStartAt), ToUtc(body.NewEndAt),
            body.ChangedByUserId, body.Reason), ct);

        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancelAppointmentBody body, CancellationToken ct)
    {
        await service.CancelAsync(id, body.ChangedByUserId, body.Reason, ct);
        return NoContent();
    }

    // "...Z" or "+02:00" are accepted; a date without a time zone is rejected
    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => throw new InvalidTimeRangeException("Dates must include a time zone, for example 2030-01-07T08:00:00Z.")
    };
}