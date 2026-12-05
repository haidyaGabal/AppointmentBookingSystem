using Booking.Application.DTOs;
using Booking.Application.Interfaces;
using Booking.Application.Services;
using Booking.Domain.Entities;
using Booking.Domain.Enums;
using Booking.Domain.Exceptions;
using Moq;
using ServiceProvider = Booking.Domain.Entities.ServiceProvider;

namespace Booking.UnitTests;

public class AppointmentLifecycleTests
{
    private static readonly DateTime Now = new(2030, 1, 1, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Monday = new(2030, 1, 7, 0, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<IAppointmentRepository> _appointments = new();
    private readonly Mock<IProviderRepository> _providers = new();
    private readonly Mock<IDateTimeProvider> _clock = new();
    private readonly AppointmentService _sut;

    private readonly Guid _providerId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();

    public AppointmentLifecycleTests()
    {
        _uow.Setup(u => u.Appointments).Returns(_appointments.Object);
        _uow.Setup(u => u.Providers).Returns(_providers.Object);
        _clock.Setup(c => c.UtcNow).Returns(Now);

        _providers
            .Setup(r => r.GetWithSchedulesAsync(_providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateProvider());

        _sut = new AppointmentService(_uow.Object, _clock.Object);
    }

    // ---------- helpers ----------

    private static DateTime At(int hour) => Monday.AddHours(hour);

    private ServiceProvider CreateProvider()
    {
        var provider = new ServiceProvider
        {
            Id = _providerId,
            HourlyRate = 100,
            IsAvailable = true,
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

    // Existing appointment on Monday 10:00 - 11:00
    private Appointment SetupAppointment(AppointmentStatus status)
    {
        var appointment = new Appointment
        {
            ProviderId = _providerId,
            StartAt = At(10),
            EndAt = At(11),
            Status = status
        };

        _appointments
            .Setup(r => r.GetByIdAsync(appointment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appointment);

        return appointment;
    }

    private void SetupOverlap(bool overlaps) =>
        _appointments
            .Setup(r => r.HasOverlapAsync(_providerId, It.IsAny<DateTime>(), It.IsAny<DateTime>(),
                It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(overlaps);

    private void VerifyNothingSaved() =>
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);

    // ---------- Confirm ----------

    [Fact]
    public async Task Confirm_Succeeds_WhenPending()
    {
        var appointment = SetupAppointment(AppointmentStatus.Pending);

        await _sut.ConfirmAsync(appointment.Id, _userId);

        Assert.Equal(AppointmentStatus.Confirmed, appointment.Status);

        var history = Assert.Single(appointment.History);
        Assert.Equal(AppointmentStatus.Pending, history.OldStatus);
        Assert.Equal(AppointmentStatus.Confirmed, history.NewStatus);

        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(AppointmentStatus.Confirmed)]
    [InlineData(AppointmentStatus.Cancelled)]
    [InlineData(AppointmentStatus.Completed)]
    [InlineData(AppointmentStatus.NoShow)]
    public async Task Confirm_Throws_WhenNotPending(AppointmentStatus status)
    {
        var appointment = SetupAppointment(status);

        await Assert.ThrowsAsync<InvalidStatusTransitionException>(
            () => _sut.ConfirmAsync(appointment.Id, _userId));

        Assert.Equal(status, appointment.Status);
        VerifyNothingSaved();
    }

    [Fact]
    public async Task Confirm_Throws_WhenAppointmentNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.ConfirmAsync(Guid.NewGuid(), _userId));

        VerifyNothingSaved();
    }

    // ---------- Cancel ----------

    [Theory]
    [InlineData(AppointmentStatus.Pending)]
    [InlineData(AppointmentStatus.Confirmed)]
    public async Task Cancel_Succeeds_WhenPendingOrConfirmed(AppointmentStatus status)
    {
        var appointment = SetupAppointment(status);

        await _sut.CancelAsync(appointment.Id, _userId, "Customer request");

        Assert.Equal(AppointmentStatus.Cancelled, appointment.Status);

        var history = Assert.Single(appointment.History);
        Assert.Equal(status, history.OldStatus);
        Assert.Equal(AppointmentStatus.Cancelled, history.NewStatus);
        Assert.Equal("Customer request", history.Reason);

        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(AppointmentStatus.Cancelled)]
    [InlineData(AppointmentStatus.Completed)]
    [InlineData(AppointmentStatus.NoShow)]
    public async Task Cancel_Throws_WhenCancelledOrCompleted(AppointmentStatus status)
    {
        var appointment = SetupAppointment(status);

        await Assert.ThrowsAsync<InvalidStatusTransitionException>(
            () => _sut.CancelAsync(appointment.Id, _userId));

        Assert.Equal(status, appointment.Status);
        VerifyNothingSaved();
    }

    // ---------- Reschedule ----------

    [Fact]
    public async Task Reschedule_Succeeds_WhenNewTimeIsFree()
    {
        var appointment = SetupAppointment(AppointmentStatus.Confirmed);
        SetupOverlap(false);

        await _sut.RescheduleAsync(new RescheduleAppointmentRequest(
            appointment.Id, At(13), At(14), _userId));

        Assert.Equal(At(13), appointment.StartAt);
        Assert.Equal(At(14), appointment.EndAt);
        Assert.Equal(AppointmentStatus.Confirmed, appointment.Status);   // status is unchanged

        var history = Assert.Single(appointment.History);
        Assert.Equal(AppointmentStatus.Confirmed, history.NewStatus);

        // The appointment must be excluded from its own overlap check
        _appointments.Verify(r => r.HasOverlapAsync(
            _providerId, At(13), At(14), appointment.Id, It.IsAny<CancellationToken>()), Times.Once);

        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Reschedule_Throws_WhenNewTimeOverlapsAnotherAppointment()
    {
        var appointment = SetupAppointment(AppointmentStatus.Pending);
        SetupOverlap(true);

        await Assert.ThrowsAsync<BookingOverlapException>(
            () => _sut.RescheduleAsync(new RescheduleAppointmentRequest(
                appointment.Id, At(13), At(14), _userId)));

        Assert.Equal(At(10), appointment.StartAt);   // unchanged
        VerifyNothingSaved();
    }

    [Fact]
    public async Task Reschedule_Throws_WhenAppointmentIsCancelled()
    {
        var appointment = SetupAppointment(AppointmentStatus.Cancelled);
        SetupOverlap(false);

        await Assert.ThrowsAsync<InvalidStatusTransitionException>(
            () => _sut.RescheduleAsync(new RescheduleAppointmentRequest(
                appointment.Id, At(13), At(14), _userId)));

        VerifyNothingSaved();
    }

    [Fact]
    public async Task Reschedule_Throws_WhenNewTimeIsOutsideWorkingHours()
    {
        var appointment = SetupAppointment(AppointmentStatus.Pending);
        SetupOverlap(false);

        await Assert.ThrowsAsync<OutsideWorkingHoursException>(
            () => _sut.RescheduleAsync(new RescheduleAppointmentRequest(
                appointment.Id, At(18), At(19), _userId)));

        VerifyNothingSaved();
    }
}