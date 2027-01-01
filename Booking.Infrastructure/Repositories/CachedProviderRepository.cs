using System.Text.Json;
using Booking.Application.Interfaces;
using Booking.Domain.Entities;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using ServiceProvider = Booking.Domain.Entities.ServiceProvider;

namespace Booking.Infrastructure.Repositories;

// Decorator: same interface as ProviderRepository, with a cache in front of it
public class CachedProviderRepository(
    ProviderRepository inner,
    IDistributedCache cache,
    ILogger<CachedProviderRepository> logger) : IProviderRepository, IProviderCache
{
    private static readonly TimeSpan Ttl = TimeSpan.FromMinutes(10);

    private static string Key(Guid providerId) => $"provider:{providerId}";

    public async Task<ServiceProvider?> GetWithSchedulesAsync(Guid providerId, CancellationToken ct = default)
    {
        var key = Key(providerId);

        // 1. Try the cache. A cache problem must never break a booking.
        try
        {
            var json = await cache.GetStringAsync(key, ct);
            if (json is not null)
            {
                var snapshot = JsonSerializer.Deserialize<ProviderSnapshot>(json);
                if (snapshot is not null)
                {
                    logger.LogInformation("Provider {ProviderId} loaded from {Source}", providerId, "cache");
                    return ToEntity(snapshot);
                }
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning("Cache read failed for provider {ProviderId}, using the database: {Reason}",
                providerId, ex.Message);
        }

        // 2. Cache miss: read the database
        var provider = await inner.GetWithSchedulesAsync(providerId, ct);
        if (provider is null) return null;

        logger.LogInformation("Provider {ProviderId} loaded from {Source}", providerId, "database");

        // 3. Store it for the next request
        try
        {
            await cache.SetStringAsync(
                key,
                JsonSerializer.Serialize(ToSnapshot(provider)),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = Ttl },
                ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning("Cache write failed for provider {ProviderId}: {Reason}", providerId, ex.Message);
        }

        return provider;
    }

    public Task<ServiceProvider?> GetForUpdateAsync(Guid providerId, CancellationToken ct = default) =>
        inner.GetForUpdateAsync(providerId, ct);

    public async Task InvalidateAsync(Guid providerId, CancellationToken ct = default)
    {
        try
        {
            await cache.RemoveAsync(Key(providerId), ct);
            logger.LogInformation("Cache entry for provider {ProviderId} removed", providerId);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The TTL is the safety net: the entry expires by itself
            logger.LogWarning("Cache invalidation failed for provider {ProviderId}: {Reason}", providerId, ex.Message);
        }
    }

    // ---- What is stored in Redis: a flat copy (the entity has links to other objects and cannot be serialized) ----

    private record ScheduleSnapshot(
        Guid Id, DayOfWeek DayOfWeek, TimeOnly StartTime, TimeOnly EndTime, DateOnly? SpecificDate, bool IsDayOff);

    private record ProviderSnapshot(
        Guid Id, Guid UserId, string Specialty, decimal HourlyRate, int SlotDurationMinutes,
        bool IsAvailable, string TimeZoneId, List<ScheduleSnapshot> Schedules);

    private static ProviderSnapshot ToSnapshot(ServiceProvider p) => new(
        p.Id, p.UserId, p.Specialty, p.HourlyRate, p.SlotDurationMinutes, p.IsAvailable, p.TimeZoneId,
        p.WorkingSchedules
            .Select(w => new ScheduleSnapshot(w.Id, w.DayOfWeek, w.StartTime, w.EndTime, w.SpecificDate, w.IsDayOff))
            .ToList());

    private static ServiceProvider ToEntity(ProviderSnapshot s)
    {
        var provider = new ServiceProvider
        {
            Id = s.Id,
            UserId = s.UserId,
            Specialty = s.Specialty,
            HourlyRate = s.HourlyRate,
            SlotDurationMinutes = s.SlotDurationMinutes,
            IsAvailable = s.IsAvailable,
            TimeZoneId = s.TimeZoneId
        };

        foreach (var w in s.Schedules)
        {
            provider.WorkingSchedules.Add(new WorkingSchedule
            {
                Id = w.Id,
                ProviderId = s.Id,
                DayOfWeek = w.DayOfWeek,
                StartTime = w.StartTime,
                EndTime = w.EndTime,
                SpecificDate = w.SpecificDate,
                IsDayOff = w.IsDayOff
            });
        }

        return provider;
    }
}