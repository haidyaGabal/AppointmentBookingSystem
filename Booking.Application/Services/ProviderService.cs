using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Booking.Application.Interfaces;
using Booking.Domain.Exceptions;

namespace Booking.Application.Services;

public class ProviderService(IUnitOfWork uow, IProviderCache cache, IDateTimeProvider clock) : IProviderService
{
    public async Task SetAvailabilityAsync(Guid providerId, bool isAvailable, CancellationToken ct = default)
    {
        var provider = await uow.Providers.GetForUpdateAsync(providerId, ct)
            ?? throw new NotFoundException("Provider not found.");

        provider.IsAvailable = isAvailable;
        provider.UpdatedAt = clock.UtcNow;

        await uow.SaveChangesAsync(ct);

        // Invalidate AFTER the database was saved. If we did it before, another request
        // could refill the cache with the old value between the two steps.
        await cache.InvalidateAsync(providerId, ct);
    }
}