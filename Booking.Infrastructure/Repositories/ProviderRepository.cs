using Booking.Application.Interfaces;
using Booking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Booking.Infrastructure.Repositories;

public class ProviderRepository(AppDbContext db) : IProviderRepository
{
    public Task<Booking.Domain.Entities.ServiceProvider?> GetWithSchedulesAsync(
        Guid providerId, CancellationToken ct = default) =>
        db.ServiceProviders
            .Include(p => p.WorkingSchedules)
            .FirstOrDefaultAsync(p => p.Id == providerId, ct);

    public Task<Booking.Domain.Entities.ServiceProvider?> GetForUpdateAsync(
        Guid providerId, CancellationToken ct = default) =>
        db.ServiceProviders.FirstOrDefaultAsync(p => p.Id == providerId, ct);
}