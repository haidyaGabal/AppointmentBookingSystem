using Booking.Application.Interfaces;
using Booking.Domain.Entities;
using Booking.Domain.Enums;
using Booking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Booking.Infrastructure.Repositories;

public class AppointmentRepository(AppDbContext db) : IAppointmentRepository
{
    public Task<Appointment?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Appointments.FirstOrDefaultAsync(a => a.Id == id, ct);

    // NewStart < ExistingEnd && NewEnd > ExistingStart (cancelled appointments are ignored)
    public Task<bool> HasOverlapAsync(
        Guid providerId, DateTime startUtc, DateTime endUtc,
        Guid? excludeAppointmentId = null, CancellationToken ct = default) =>
        db.Appointments.AnyAsync(a =>
            a.ProviderId == providerId &&
            a.Status != AppointmentStatus.Cancelled &&
            (excludeAppointmentId == null || a.Id != excludeAppointmentId) &&
            a.StartAt < endUtc &&
            a.EndAt > startUtc, ct);

    public async Task AddAsync(Appointment appointment, CancellationToken ct = default) =>
        await db.Appointments.AddAsync(appointment, ct);
}