using Booking.Application.DTOs;
using Booking.Application.Interfaces;
using Booking.Domain.Entities;
using Booking.Domain.Enums;
using Booking.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Booking.Application.Services;

public class AppointmentService(IUnitOfWork uow,IDateTimeProvider clock,ILogger<AppointmentService>? logger = null) : IAppointmentService
{
    // ---------- Book ----------

    public async Task<Guid> BookAppointmentAsync(BookAppointmentRequest request, CancellationToken ct = default)
    {
        ValidateTimeRange(request.StartAt, request.EndAt);
        await uow.LockProviderAsync(request.ProviderId, ct);
        var provider = await uow.Providers.GetWithSchedulesAsync(request.ProviderId, ct)
            ?? throw new NotFoundException("Provider not found.");

        await ValidateSlotAsync(provider, request.StartAt, request.EndAt, null, ct);

        var appointment = new Appointment
        {
            ProviderId = request.ProviderId,
            CustomerId = request.CustomerId,
            StartAt = request.StartAt,
            EndAt = request.EndAt,
            Status = AppointmentStatus.Pending,
            ServiceTitle = request.ServiceTitle,
            Notes = request.Notes,
            Price = CalculatePrice(provider, request.StartAt, request.EndAt)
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
        logger?.LogInformation(
            "Appointment {AppointmentId} booked for provider {ProviderId} from {StartAt:o} to {EndAt:o}",
            appointment.Id, request.ProviderId, request.StartAt, request.EndAt);

        return appointment.Id;
    }

    // ---------- Confirm ----------

    public async Task ConfirmAsync(Guid appointmentId, Guid changedByUserId, CancellationToken ct = default)
    {
        var appointment = await GetAppointmentAsync(appointmentId, ct);

        if (appointment.Status != AppointmentStatus.Pending)
            throw new InvalidStatusTransitionException(
                $"Cannot confirm an appointment with status {appointment.Status}.");

        ChangeStatus(appointment, AppointmentStatus.Confirmed, changedByUserId, "Confirmed");
        await uow.SaveChangesAsync(ct);
        logger?.LogInformation("Appointment {AppointmentId} confirmed by {UserId}", appointmentId, changedByUserId);
    }

    // ---------- Reschedule ----------

    public async Task RescheduleAsync(RescheduleAppointmentRequest request, CancellationToken ct = default)
    {
        var appointment = await GetAppointmentAsync(request.AppointmentId, ct);

        if (appointment.Status is not (AppointmentStatus.Pending or AppointmentStatus.Confirmed))
            throw new InvalidStatusTransitionException(
                $"Cannot reschedule an appointment with status {appointment.Status}.");

        ValidateTimeRange(request.NewStartAt, request.NewEndAt);
        await uow.LockProviderAsync(appointment.ProviderId, ct);
        var provider = await uow.Providers.GetWithSchedulesAsync(appointment.ProviderId, ct)
            ?? throw new NotFoundException("Provider not found.");

        // Exclude this appointment, so it doesn't conflict with itself
        await ValidateSlotAsync(provider, request.NewStartAt, request.NewEndAt, appointment.Id, ct);

        var oldStart = appointment.StartAt;
        var oldEnd = appointment.EndAt;

        appointment.StartAt = request.NewStartAt;
        appointment.EndAt = request.NewEndAt;
        appointment.Price = CalculatePrice(provider, request.NewStartAt, request.NewEndAt);
        appointment.UpdatedAt = clock.UtcNow;

        appointment.History.Add(new AppointmentHistory
        {
            AppointmentId = appointment.Id,
            OldStatus = appointment.Status,
            NewStatus = appointment.Status,
            ChangedByUserId = request.ChangedByUserId,
            Reason = request.Reason ?? $"Rescheduled from {oldStart:u}-{oldEnd:u}"
        });

        await uow.SaveChangesAsync(ct);
        logger?.LogInformation(
            "Appointment {AppointmentId} rescheduled from {OldStart:o} to {NewStart:o}",
            appointment.Id, oldStart, request.NewStartAt);
    }

    // ---------- Cancel ----------

    public async Task CancelAsync(Guid appointmentId, Guid changedByUserId, string? reason = null, CancellationToken ct = default)
    {
        var appointment = await GetAppointmentAsync(appointmentId, ct);

        if (appointment.Status is not (AppointmentStatus.Pending or AppointmentStatus.Confirmed))
            throw new InvalidStatusTransitionException(
                $"Cannot cancel an appointment with status {appointment.Status}.");

        ChangeStatus(appointment, AppointmentStatus.Cancelled, changedByUserId, reason ?? "Cancelled");
        await uow.SaveChangesAsync(ct);
        logger?.LogInformation(
            "Appointment {AppointmentId} cancelled by {UserId}. Reason: {Reason}",
            appointmentId, changedByUserId, reason ?? "none");
    }

    // ---------- Private helpers ----------

    private async Task<Appointment> GetAppointmentAsync(Guid id, CancellationToken ct) =>
        await uow.Appointments.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Appointment not found.");

    private void ChangeStatus(Appointment appointment, AppointmentStatus newStatus, Guid userId, string reason)
    {
        appointment.History.Add(new AppointmentHistory
        {
            AppointmentId = appointment.Id,
            OldStatus = appointment.Status,
            NewStatus = newStatus,
            ChangedByUserId = userId,
            Reason = reason
        });

        appointment.Status = newStatus;
        appointment.UpdatedAt = clock.UtcNow;
    }

    private void ValidateTimeRange(DateTime start, DateTime end)
    {
        if (end <= start)
            throw new InvalidTimeRangeException("End time must be after start time.");

        if (start <= clock.UtcNow)
            throw new InvalidTimeRangeException("Appointment must be in the future.");
    }

    private async Task ValidateSlotAsync(
        Booking.Domain.Entities.ServiceProvider provider,
        DateTime start, DateTime end, Guid? excludeAppointmentId, CancellationToken ct)
    {
        if (!provider.IsAvailable)
            throw new ProviderUnavailableException();

        if (!IsInsideWorkingHours(provider, start, end))
            throw new OutsideWorkingHoursException();

        var overlaps = await uow.Appointments.HasOverlapAsync(
            provider.Id, start, end, excludeAppointmentId, ct);

        if (overlaps)
            throw new BookingOverlapException();
    }

    private static decimal CalculatePrice(Booking.Domain.Entities.ServiceProvider provider, DateTime start, DateTime end) =>
        Math.Round(provider.HourlyRate * (decimal)(end - start).TotalHours, 2);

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