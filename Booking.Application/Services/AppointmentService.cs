using Booking.Application.DTOs;
using Booking.Application.Interfaces;
using Booking.Domain.Entities;
using Booking.Domain.Enums;
using Booking.Domain.Exceptions;

namespace Booking.Application.Services;

public class AppointmentService(IUnitOfWork uow, IDateTimeProvider clock) : IAppointmentService
{
    public async Task<Guid> BookAppointmentAsync(BookAppointmentRequest request, CancellationToken ct = default)
    {
        // 1. Valid time range, in the future
        if (request.EndAt <= request.StartAt)
            throw new InvalidTimeRangeException("End time must be after start time.");

        if (request.StartAt <= clock.UtcNow)
            throw new InvalidTimeRangeException("Appointment must be in the future.");

        // 2. Provider exists and accepts bookings
        var provider = await uow.Providers.GetWithSchedulesAsync(request.ProviderId, ct)
            ?? throw new NotFoundException("Provider not found.");

        if (!provider.IsAvailable)
            throw new ProviderUnavailableException();

        // 3. Inside working hours (provider's local time)
        if (!IsInsideWorkingHours(provider, request.StartAt, request.EndAt))
            throw new OutsideWorkingHoursException();

        // 4. No overlap with an active appointment
        var overlaps = await uow.Appointments.HasOverlapAsync(
            request.ProviderId, request.StartAt, request.EndAt, null, ct);

        if (overlaps)
            throw new BookingOverlapException();

        // 5. Create the appointment + first history record
        var hours = (decimal)(request.EndAt - request.StartAt).TotalHours;

        var appointment = new Appointment
        {
            ProviderId = request.ProviderId,
            CustomerId = request.CustomerId,
            StartAt = request.StartAt,
            EndAt = request.EndAt,
            Status = AppointmentStatus.Pending,
            ServiceTitle = request.ServiceTitle,
            Notes = request.Notes,
            Price = Math.Round(provider.HourlyRate * hours, 2)
        };

        appointment.History.Add(new AppointmentHistory
        {
            AppointmentId = appointment.Id,
            OldStatus = null,
            NewStatus = AppointmentStatus.Pending,
            ChangedByUserId = request.CustomerId,
            Reason = "Created"
        });

        await uow.Appointments.AddAsync(appointment, ct);
        await uow.SaveChangesAsync(ct);

        return appointment.Id;
    }

    private static bool IsInsideWorkingHours(Booking.Domain.Entities.ServiceProvider provider, DateTime startUtc, DateTime endUtc)
    {
        var tz = TimeZoneInfo.FindSystemTimeZoneById(provider.TimeZoneId);
        var start = TimeZoneInfo.ConvertTimeFromUtc(startUtc, tz);
        var end = TimeZoneInfo.ConvertTimeFromUtc(endUtc, tz);

        // An appointment cannot cross midnight
        if (start.Date != end.Date) return false;

        var date = DateOnly.FromDateTime(start);

        // A specific-date row (holiday / exception) wins over the weekly schedule
        var rows = provider.WorkingSchedules.Where(s => s.SpecificDate == date).ToList();
        if (rows.Count == 0)
            rows = provider.WorkingSchedules
                .Where(s => s.SpecificDate == null && s.DayOfWeek == start.DayOfWeek)
                .ToList();

        var from = TimeOnly.FromDateTime(start);
        var to = TimeOnly.FromDateTime(end);

        return rows.Any(s => !s.IsDayOff && s.StartTime <= from && s.EndTime >= to);
    }
}