using Booking.Application.DTOs;
using Booking.Domain.Entities;
using Booking.Domain.Enums;
using Booking.Infrastructure.Repositories;
using Booking.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using ServiceProvider = Booking.Domain.Entities.ServiceProvider;

namespace Booking.IntegrationTests;

public class ReadSideIntegrationTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>
{
    private static readonly DateTime Future = new(2030, 1, 7, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Past = new(2020, 1, 6, 8, 0, 0, DateTimeKind.Utc);

    private async Task<(Guid ProviderId, Guid CustomerId)> SeedAsync()
    {
        await using var db = fixture.CreateContext();

        var customer = new ApplicationUser
        {
            FullName = "Sara Customer",
            Email = $"{Guid.NewGuid()}@test.com",
            Role = UserRole.Customer
        };
        var providerUser = new ApplicationUser
        {
            FullName = "Dr. Omar",
            Email = $"{Guid.NewGuid()}@test.com",
            Role = UserRole.Provider
        };
        var provider = new ServiceProvider
        {
            UserId = providerUser.Id,
            Specialty = "Dentist",
            HourlyRate = 100,
            TimeZoneId = "UTC"
        };

        db.AddRange(customer, providerUser, provider);
        await db.SaveChangesAsync();

        return (provider.Id, customer.Id);
    }

    private async Task<Appointment> AddAppointmentAsync(
        Guid providerId, Guid customerId, DateTime start, AppointmentStatus status)
    {
        await using var db = fixture.CreateContext();

        var appointment = new Appointment
        {
            ProviderId = providerId,
            CustomerId = customerId,
            StartAt = start,
            EndAt = start.AddHours(1),
            Status = status,
            ServiceTitle = "Checkup",
            Price = 100
        };

        db.Appointments.Add(appointment);
        await db.SaveChangesAsync();
        return appointment;
    }

    [Fact]
    public async Task GetById_ReturnsDetailsWithNamesFromTheView()
    {
        var (providerId, customerId) = await SeedAsync();
        var appointment = await AddAppointmentAsync(providerId, customerId, Future, AppointmentStatus.Pending);

        await using var db = fixture.CreateContext();
        var result = await new AppointmentQueries(db).GetByIdAsync(appointment.Id);

        Assert.NotNull(result);
        Assert.Equal("Sara Customer", result.CustomerName);
        Assert.Equal("Dr. Omar", result.ProviderName);
        Assert.Equal("Dentist", result.ProviderSpecialty);
        Assert.Equal(DateTimeKind.Utc, result.StartAt.Kind);
    }

    [Fact]
    public async Task Search_FiltersByProviderAndStatus()
    {
        var (providerId, customerId) = await SeedAsync();
        var (otherProviderId, _) = await SeedAsync();

        var pending = await AddAppointmentAsync(providerId, customerId, Future, AppointmentStatus.Pending);
        await AddAppointmentAsync(providerId, customerId, Future.AddDays(1), AppointmentStatus.Cancelled);
        await AddAppointmentAsync(otherProviderId, customerId, Future, AppointmentStatus.Pending);

        await using var db = fixture.CreateContext();
        var result = await new AppointmentQueries(db).SearchAsync(
            new AppointmentSearch(ProviderId: providerId, Status: AppointmentStatus.Pending));

        var single = Assert.Single(result);
        Assert.Equal(pending.Id, single.AppointmentId);
    }

    [Fact]
    public async Task CompleteExpired_OnlyCompletesConfirmedAppointmentsThatEnded_AndWritesHistory()
    {
        var (providerId, customerId) = await SeedAsync();

        var expiredConfirmed = await AddAppointmentAsync(providerId, customerId, Past, AppointmentStatus.Confirmed);
        var expiredPending = await AddAppointmentAsync(providerId, customerId, Past.AddDays(1), AppointmentStatus.Pending);
        var futureConfirmed = await AddAppointmentAsync(providerId, customerId, Future, AppointmentStatus.Confirmed);

        int count;
        await using (var db = fixture.CreateContext())
            count = await new AppointmentMaintenance(db).CompleteExpiredAppointmentsAsync();

        Assert.Equal(1, count);

        await using var check = fixture.CreateContext();

        var completed = await check.Appointments.Include(a => a.History).SingleAsync(a => a.Id == expiredConfirmed.Id);
        Assert.Equal(AppointmentStatus.Completed, completed.Status);

        var history = Assert.Single(completed.History);
        Assert.Equal(AppointmentStatus.Confirmed, history.OldStatus);
        Assert.Equal(AppointmentStatus.Completed, history.NewStatus);
        Assert.Null(history.ChangedByUserId);

        Assert.Equal(AppointmentStatus.Pending,
            (await check.Appointments.SingleAsync(a => a.Id == expiredPending.Id)).Status);
        Assert.Equal(AppointmentStatus.Confirmed,
            (await check.Appointments.SingleAsync(a => a.Id == futureConfirmed.Id)).Status);
    }
}