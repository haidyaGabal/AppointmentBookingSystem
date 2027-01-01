using Booking.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;



namespace Booking.Application.Interfaces;

public interface IProviderRepository
{
    /// <summary>Provider with working schedules. May come from the cache (read only).</summary>
    Task<Booking.Domain.Entities.ServiceProvider?> GetWithSchedulesAsync(Guid providerId, CancellationToken ct = default);

    /// <summary>Tracked provider from the database, for changes. Never cached.</summary>
    Task<Booking.Domain.Entities.ServiceProvider?> GetForUpdateAsync(Guid providerId, CancellationToken ct = default);
}