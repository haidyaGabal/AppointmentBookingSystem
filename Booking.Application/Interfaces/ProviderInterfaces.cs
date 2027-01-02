namespace Booking.Application.Interfaces;

public interface IProviderCache
{
    /// <summary>Removes the cached copy of a provider, so the next read goes to the database.</summary>
    Task InvalidateAsync(Guid providerId, CancellationToken ct = default);
}

public interface IProviderService
{
    Task SetAvailabilityAsync(Guid providerId, bool isAvailable, CancellationToken ct = default);
}