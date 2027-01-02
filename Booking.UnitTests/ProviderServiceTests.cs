using Booking.Application.Interfaces;
using Booking.Application.Services;
using Booking.Domain.Exceptions;
using Moq;
using ServiceProvider = Booking.Domain.Entities.ServiceProvider;

namespace Booking.UnitTests;

public class ProviderServiceTests
{
    private static readonly DateTime Now = new(2030, 1, 1, 8, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<IProviderRepository> _providers = new();
    private readonly Mock<IProviderCache> _cache = new();
    private readonly Mock<IDateTimeProvider> _clock = new();
    private readonly ProviderService _sut;

    private readonly Guid _providerId = Guid.NewGuid();

    public ProviderServiceTests()
    {
        _uow.Setup(u => u.Providers).Returns(_providers.Object);
        _clock.Setup(c => c.UtcNow).Returns(Now);
        _sut = new ProviderService(_uow.Object, _cache.Object, _clock.Object);
    }

    [Fact]
    public async Task SetAvailability_SavesFirst_ThenInvalidatesTheCache()
    {
        var provider = new ServiceProvider { Id = _providerId, IsAvailable = true };
        _providers.Setup(r => r.GetForUpdateAsync(_providerId, It.IsAny<CancellationToken>())).ReturnsAsync(provider);

        var calls = new List<string>();
        _uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("save"))
            .ReturnsAsync(1);
        _cache.Setup(c => c.InvalidateAsync(_providerId, It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("invalidate"))
            .Returns(Task.CompletedTask);

        await _sut.SetAvailabilityAsync(_providerId, false);

        Assert.False(provider.IsAvailable);
        Assert.Equal(Now, provider.UpdatedAt);
        Assert.Equal(new[] { "save", "invalidate" }, calls);   // the order matters
    }

    [Fact]
    public async Task SetAvailability_Throws_WhenProviderNotFound()
    {
        _providers.Setup(r => r.GetForUpdateAsync(_providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ServiceProvider?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.SetAvailabilityAsync(_providerId, false));

        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _cache.Verify(c => c.InvalidateAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}