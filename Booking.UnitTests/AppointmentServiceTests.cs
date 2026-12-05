using Booking.Application.DTOs;
using Booking.Application.Interfaces;
using Booking.Application.Services;
using Booking.Domain.Entities;
using Booking.Domain.Enums;
using Booking.Domain.Exceptions;
using Moq;
using ServiceProvider = Booking.Domain.Entities.ServiceProvider;

namespace Booking.UnitTests;

public class AppointmentServiceTests
{
    // "Now" is Tuesday 2030-01-01, the appointments are on Monday 2030-01-07
    private static readonly DateTime Now = new(2030, 1, 1, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Monday = new(2030, 1, 7, 0, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<IAppointmentRepository> _appointments = new();
    private readonly Mock<IProviderRepository> _providers = new();
    private readonly Mock<IDateTimeProvider> _clock = new();
    private readonly AppointmentService _sut;

    private readonly Guid _providerId = Guid.NewGuid();
    private readonly Guid _customerId = Guid.NewGuid();

    public AppointmentServiceTests()
    {
        _uow.Setup(u => u.Appointments).Returns(_appointments.Object);
        _uow.Setup(u => u.Providers).Returns(_providers.Object);
        _clock.Setup(c => c.UtcNow).Returns(Now);
        _sut = new AppointmentService(_uow.Object, _clock.Object);
    }

    // ---------- helpers ----------

    private static DateTime At(int hour, int minute = 0) => Monday.AddHours(hour).AddMinutes(minute);

    private BookAppointmentRequest Request(DateTime start, DateTime end) =>
        new(_providerId, _customerId, start, end, "Consultation");

    // Provider who works Mondays 09:00 - 17:00 (UTC)
    private ServiceProvider CreateProvider(bool available = true)
    {
        var provider = new ServiceProvider
        {
            Id = _providerId,
            HourlyRate = 100,
            IsAvailable = available,
            TimeZoneId = "UTC"
        };

        provider.WorkingSchedules.Add(new WorkingSchedule
        {
            ProviderId = _providerId,
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(17, 0)
        });

        return provider;
    }

    private void SetupProvider(ServiceProvider? provider) =>
        _providers
            .Setup(r => r.GetWithSchedulesAsync(_providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(provider);

    private void SetupOverlap(bool overlaps) =>
        _appointments
            .Setup(r => r.HasOverlapAsync(_providerId, It.IsAny<DateTime>(), It.IsAny<DateTime>(),
                It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(overlaps);

    private void VerifyNothingSaved()
    {
        _appointments.Verify(r => r.AddAsync(It.IsAny<Appointment>(), It.IsAny<CancellationToken>()), Times.Never);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    // ---------- tests ----------

    [Fact]
    public async Task Book_Succeeds_WhenFutureInsideHoursAndNoOverlap()
    {
        // Arrange
        SetupProvider(CreateProvider());
        SetupOverlap(false);

        // Act
        var id = await _sut.BookAppointmentAsync(Request(At(10), At(11)));

        // Assert
        Assert.NotEqual(Guid.Empty, id);

        _appointments.Verify(r => r.AddAsync(
            It.Is<Appointment>(a =>
                a.Status == AppointmentStatus.Pending &&
                a.Price == 100m &&
                a.History.Count == 1),
            It.IsAny<CancellationToken>()), Times.Once);

        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Book_Throws_WhenTimeOverlaps()
    {
        SetupProvider(CreateProvider());
        SetupOverlap(true);

        await Assert.ThrowsAsync<BookingOverlapException>(
            () => _sut.BookAppointmentAsync(Request(At(10), At(11))));

        VerifyNothingSaved();
    }

    [Theory]
    [InlineData(7, 8)]    // before opening
    [InlineData(16, 18)]  // starts inside, ends after closing
    [InlineData(20, 21)]  // after closing
    public async Task Book_Throws_WhenOutsideWorkingHours(int startHour, int endHour)
    {
        SetupProvider(CreateProvider());
        SetupOverlap(false);

        await Assert.ThrowsAsync<OutsideWorkingHoursException>(
            () => _sut.BookAppointmentAsync(Request(At(startHour), At(endHour))));

        VerifyNothingSaved();
    }

    [Fact]
    public async Task Book_Throws_WhenProviderDoesNotWorkThatDay()
    {
        SetupProvider(CreateProvider());   // works Mondays only
        SetupOverlap(false);

        var tuesday10 = At(10).AddDays(1);

        await Assert.ThrowsAsync<OutsideWorkingHoursException>(
            () => _sut.BookAppointmentAsync(Request(tuesday10, tuesday10.AddHours(1))));

        VerifyNothingSaved();
    }

    [Fact]
    public async Task Book_Throws_WhenSpecificDateIsDayOff()
    {
        var provider = CreateProvider();
        provider.WorkingSchedules.Add(new WorkingSchedule
        {
            ProviderId = _providerId,
            SpecificDate = DateOnly.FromDateTime(Monday),
            IsDayOff = true
        });
        SetupProvider(provider);
        SetupOverlap(false);

        await Assert.ThrowsAsync<OutsideWorkingHoursException>(
            () => _sut.BookAppointmentAsync(Request(At(10), At(11))));

        VerifyNothingSaved();
    }

    [Fact]
    public async Task Book_Throws_WhenStartIsInThePast()
    {
        SetupProvider(CreateProvider());
        SetupOverlap(false);

        await Assert.ThrowsAsync<InvalidTimeRangeException>(
            () => _sut.BookAppointmentAsync(Request(Now.AddHours(-2), Now.AddHours(-1))));

        VerifyNothingSaved();
    }

    [Fact]
    public async Task Book_Throws_WhenEndIsBeforeStart()
    {
        SetupProvider(CreateProvider());
        SetupOverlap(false);

        await Assert.ThrowsAsync<InvalidTimeRangeException>(
            () => _sut.BookAppointmentAsync(Request(At(11), At(10))));

        VerifyNothingSaved();
    }

    [Fact]
    public async Task Book_Throws_WhenProviderNotFound()
    {
        SetupProvider(null);

        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.BookAppointmentAsync(Request(At(10), At(11))));

        VerifyNothingSaved();
    }

    [Fact]
    public async Task Book_Throws_WhenProviderIsUnavailable()
    {
        SetupProvider(CreateProvider(available: false));

        await Assert.ThrowsAsync<ProviderUnavailableException>(
            () => _sut.BookAppointmentAsync(Request(At(10), At(11))));

        VerifyNothingSaved();
    }
}