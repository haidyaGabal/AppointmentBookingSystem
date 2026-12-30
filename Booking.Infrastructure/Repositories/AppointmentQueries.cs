using Booking.Application.DTOs;
using Booking.Application.Interfaces;
using Booking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Booking.Infrastructure.Repositories;

public class AppointmentQueries(AppDbContext db) : IAppointmentQueries
{
    public Task<AppointmentDetailsDto?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.AppointmentDetails.AsNoTracking().FirstOrDefaultAsync(x => x.AppointmentId == id, ct);

    public async Task<IReadOnlyList<AppointmentDetailsDto>> SearchAsync(AppointmentSearch filter, CancellationToken ct = default)
    {
        var query = db.AppointmentDetails.AsNoTracking();

        if (filter.ProviderId is { } providerId) query = query.Where(x => x.ProviderId == providerId);
        if (filter.CustomerId is { } customerId) query = query.Where(x => x.CustomerId == customerId);
        if (filter.Status is { } status) query = query.Where(x => x.Status == status);
        if (filter.From is { } from) query = query.Where(x => x.EndAt > from);
        if (filter.To is { } to) query = query.Where(x => x.StartAt < to);

        var page = Math.Max(filter.Page, 1);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);

        return await query
            .OrderBy(x => x.StartAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
    }
}