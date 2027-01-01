using Booking.Application.Services;
using Booking.Domain.Entities;
using Booking.Domain.Enums;
using Booking.Infrastructure.Persistence;
using Booking.Infrastructure.Repositories;
using Booking.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using ServiceProvider = Booking.Domain.Entities.ServiceProvider;

namespace Booking.IntegrationTests;

public class ProviderCacheIntegrationTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>
{
    private async Task<Guid> SeedProviderAsync()
    {
        await using var db = fixture.CreateContext();

        var user = new ApplicationUser
        {
            FullName = "Dr. Cache",
            Email = $"{Guid.NewGuid()}@test.com",
            Role = UserRole.Provider
        };
        var provider = new ServiceProvider
        {
            UserId = user.Id,
            Specialty = "Dentist",
            HourlyRate = 100,
            TimeZoneId = "UTC"
        };
        provider.WorkingSchedules.Add(new WorkingSchedule
        {
            ProviderId = provider.Id,
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(17, 0)
        });

        db.AddRange(user, provider);
        await db.SaveChangesAsync();

        return provider.Id;
    }

    // A real cache implementation that lives in memory (same interface as Redis)
    private static IDistributedCache NewCache() =>
        new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));

    private static CachedProviderRepository NewRepo(AppDbContext db, IDistributedCache cache) =>
        new(new ProviderRepository(db), cache, NullLogger<CachedProviderRepository>.Instance);

    [Fact]
    public async Task Read_IsServedFromCache_UntilTheEntryIsInvalidated()
    {
        var providerId = await SeedProviderAsync();
        var cache = NewCache();

        // 1st read: database, fills the cache
        await using (var db = fixture.CreateContext())
            Assert.True((await NewRepo(db, cache).GetWithSchedulesAsync(providerId))!.IsAvailable);

        // Change the database directly, bypassing the cache
        await using (var db = fixture.CreateContext())
        {
            var provider = await db.ServiceProviders.SingleAsync(p => p.Id == providerId);
            provider.IsAvailable = false;
            await db.SaveChangesAsync();
        }

        // 2nd read: still the OLD value, so it really comes from the cache
        await using (var db = fixture.CreateContext())
            Assert.True((await NewRepo(db, cache).GetWithSchedulesAsync(providerId))!.IsAvailable);

        // After invalidation the next read goes to the database and sees the new value
        await using (var db = fixture.CreateContext())
        {
            var repo = NewRepo(db, cache);
            await repo.InvalidateAsync(providerId);

            Assert.False((await repo.GetWithSchedulesAsync(providerId))!.IsAvailable);
        }
    }

    [Fact]
    public async Task CachedCopy_KeepsTheWorkingSchedule()
    {
        var providerId = await SeedProviderAsync();
        var cache = NewCache();

        await using (var db = fixture.CreateContext())
            await NewRepo(db, cache).GetWithSchedulesAsync(providerId);   // fills the cache

        await using (var db = fixture.CreateContext())
        {
            var fromCache = await NewRepo(db, cache).GetWithSchedulesAsync(providerId);

            var schedule = Assert.Single(fromCache!.WorkingSchedules);
            Assert.Equal(DayOfWeek.Monday, schedule.DayOfWeek);
            Assert.Equal(new TimeOnly(9, 0), schedule.StartTime);
            Assert.Equal(new TimeOnly(17, 0), schedule.EndTime);
            Assert.Equal("UTC", fromCache.TimeZoneId);
        }
    }

    [Fact]
    public async Task SetAvailability_ChangesTheDatabase_AndClearsTheCache()
    {
        var providerId = await SeedProviderAsync();
        var cache = NewCache();

        await using (var db = fixture.CreateContext())
            await NewRepo(db, cache).GetWithSchedulesAsync(providerId);   // fills the cache

        await using (var db = fixture.CreateContext())
        {
            var repo = NewRepo(db, cache);
            var service = new ProviderService(
                new UnitOfWork(db, new AppointmentRepository(db), repo), repo, new SystemDateTimeProvider());

            await service.SetAvailabilityAsync(providerId, false);
        }

        await using (var db = fixture.CreateContext())
            Assert.False((await NewRepo(db, cache).GetWithSchedulesAsync(providerId))!.IsAvailable);
    }

    [Fact]
    public async Task WhenTheCacheIsDown_TheDatabaseIsUsed()
    {
        var providerId = await SeedProviderAsync();

        var brokenCache = new Mock<IDistributedCache>();
        brokenCache.Setup(c => c.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Redis is down"));
        brokenCache.Setup(c => c.SetAsync(It.IsAny<string>(), It.IsAny<byte[]>(),
                It.IsAny<DistributedCacheEntryOptions>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Redis is down"));
        brokenCache.Setup(c => c.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Redis is down"));

        await using var db = fixture.CreateContext();
        var repo = NewRepo(db, brokenCache.Object);

        var provider = await repo.GetWithSchedulesAsync(providerId);
        await repo.InvalidateAsync(providerId);   // must not throw either

        Assert.NotNull(provider);
        Assert.Equal(providerId, provider.Id);
    }
}