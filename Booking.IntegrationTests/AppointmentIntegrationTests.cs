using Booking.Application.DTOs;
using Booking.Application.Services;
using Booking.Domain.Entities;
using Booking.Domain.Enums;
using Booking.Domain.Exceptions;
using Booking.Infrastructure.Persistence;
using Booking.Infrastructure.Repositories;
using Booking.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using ServiceProvider = Booking.Domain.Entities.ServiceProvider;

namespace Booking.IntegrationTests;

// Creates the test database once, using the real migrations
public class DatabaseFixture : IDisposable
{
    private const string ConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=AppointmentBookingTestDb;Trusted_Connection=True;TrustServerCertificate=True";

    public DatabaseFixture()
    {
        using var db = CreateContext();
        db.Database.EnsureDeleted();
        db.Database.Migrate();
    }

    public AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(ConnectionString).Options);

    public void Dispose()
    {
        using var db = CreateContext();
        db.Database.EnsureDeleted();
    }
}

public class AppointmentIntegrationTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>
{
    // Monday, far in the future, so "must be in the future" always passes
    private static readonly DateTime Monday = new(2030, 1, 7, 0, 0, 0, DateTimeKind.Utc);

    private static DateTime At(double hour) => Monday.AddHours(hour);

    // ---------- helpers ----------

    // Every test creates its own provider, so tests never affect each other
    private async Task<(Guid ProviderId, Guid CustomerId)> SeedAsync()
    {
        await using var db = fixture.CreateContext();

        var customer = new ApplicationUser
        {
            FullName = "Test Customer",
            Email = $"{Guid.NewGuid()}@test.com",
            Role = UserRole.Customer
        };
        var providerUser = new ApplicationUser
        {
            FullName = "Test Provider",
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
        provider.WorkingSchedules.Add(new WorkingSchedule
        {
            ProviderId = provider.Id,
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(17, 0)
        });

        db.AddRange(customer, providerUser, provider);
        await db.SaveChangesAsync();

        return (provider.Id, customer.Id);
    }

    private async Task<Appointment> AddAppointmentAsync(
        Guid providerId, Guid customerId, double startHour, double endHour,
        AppointmentStatus status = AppointmentStatus.Confirmed)
    {
        await using var db = fixture.CreateContext();

        var appointment = new Appointment
        {
            ProviderId = providerId,
            CustomerId = customerId,
            StartAt = At(startHour),
            EndAt = At(endHour),
            Status = status,
            ServiceTitle = "Test"
        };

        db.Appointments.Add(appointment);
        await db.SaveChangesAsync();
        return appointment;
    }

    private async Task<bool> HasOverlapAsync(Guid providerId, double startHour, double endHour, Guid? exclude = null)
    {
        await using var db = fixture.CreateContext();
        return await new AppointmentRepository(db)
            .HasOverlapAsync(providerId, At(startHour), At(endHour), exclude);
    }

    // A new DbContext + service per call, like a new HTTP request
    private static AppointmentService CreateService(AppDbContext db) =>
        new(new UnitOfWork(db, new AppointmentRepository(db), new ProviderRepository(db)),
            new SystemDateTimeProvider());

    // ---------- overlap query ----------

    [Theory]
    [InlineData(9.5, 10.5)]    // starts before, ends inside
    [InlineData(10.5, 11.5)]   // starts inside, ends after
    [InlineData(10, 11)]       // identical
    [InlineData(9, 12)]        // contains the existing one
    [InlineData(10.25, 10.75)] // inside the existing one
    public async Task Overlap_ReturnsTrue_WhenTimesOverlap(double start, double end)
    {
        var (providerId, customerId) = await SeedAsync();
        await AddAppointmentAsync(providerId, customerId, 10, 11);

        Assert.True(await HasOverlapAsync(providerId, start, end));
    }

    [Theory]
    [InlineData(9, 10)]    // ends exactly when the existing one starts
    [InlineData(11, 12)]   // starts exactly when the existing one ends
    public async Task Overlap_ReturnsFalse_WhenTouchingBoundary(double start, double end)
    {
        var (providerId, customerId) = await SeedAsync();
        await AddAppointmentAsync(providerId, customerId, 10, 11);

        Assert.False(await HasOverlapAsync(providerId, start, end));
    }

    [Fact]
    public async Task Overlap_ReturnsFalse_WhenExistingAppointmentIsCancelled()
    {
        var (providerId, customerId) = await SeedAsync();
        await AddAppointmentAsync(providerId, customerId, 10, 11, AppointmentStatus.Cancelled);

        Assert.False(await HasOverlapAsync(providerId, 10, 11));
    }

    [Fact]
    public async Task Overlap_ReturnsFalse_ForAnotherProvider()
    {
        var (providerA, customerId) = await SeedAsync();
        var (providerB, _) = await SeedAsync();
        await AddAppointmentAsync(providerA, customerId, 10, 11);

        Assert.False(await HasOverlapAsync(providerB, 10, 11));
    }

    [Fact]
    public async Task Overlap_ReturnsFalse_WhenOnlyConflictIsTheExcludedAppointment()
    {
        var (providerId, customerId) = await SeedAsync();
        var existing = await AddAppointmentAsync(providerId, customerId, 10, 11);

        Assert.False(await HasOverlapAsync(providerId, 10, 11, exclude: existing.Id));
    }

    // ---------- full flow with the real database ----------

    [Fact]
    public async Task Confirm_SavesStatusAndInsertsHistoryRow()
    {
        var (providerId, customerId) = await SeedAsync();
        Guid id;

        await using (var db = fixture.CreateContext())
            id = await CreateService(db).BookAppointmentAsync(
                new BookAppointmentRequest(providerId, customerId, At(10), At(11), "Checkup"));

        await using (var db = fixture.CreateContext())
            await CreateService(db).ConfirmAsync(id, customerId);

        await using (var db = fixture.CreateContext())
        {
            var saved = await db.Appointments.Include(a => a.History).SingleAsync(a => a.Id == id);

            Assert.Equal(AppointmentStatus.Confirmed, saved.Status);
            Assert.Equal(2, saved.History.Count);   // "Created" + "Confirmed"
        }
    }

    [Fact]
    public async Task Book_Throws_WhenSlotIsAlreadyTaken()
    {
        var (providerId, customerId) = await SeedAsync();

        await using (var db = fixture.CreateContext())
            await CreateService(db).BookAppointmentAsync(
                new BookAppointmentRequest(providerId, customerId, At(10), At(11), "First"));

        await using (var db = fixture.CreateContext())
            await Assert.ThrowsAsync<BookingOverlapException>(() =>
                CreateService(db).BookAppointmentAsync(
                    new BookAppointmentRequest(providerId, customerId, At(10.5), At(11.5), "Second")));
    }

    [Fact]
    public async Task Book_Succeeds_WhenStartingExactlyWhenAnotherEnds()
    {
        var (providerId, customerId) = await SeedAsync();

        await using (var db = fixture.CreateContext())
            await CreateService(db).BookAppointmentAsync(
                new BookAppointmentRequest(providerId, customerId, At(10), At(11), "First"));

        await using (var db = fixture.CreateContext())
        {
            var id = await CreateService(db).BookAppointmentAsync(
                new BookAppointmentRequest(providerId, customerId, At(11), At(12), "Second"));

            Assert.NotEqual(Guid.Empty, id);
        }
    }

    [Fact]
    public async Task Reschedule_Succeeds_WhenNewTimeOverlapsItsOwnOldTime()
    {
        var (providerId, customerId) = await SeedAsync();
        Guid id;

        await using (var db = fixture.CreateContext())
            id = await CreateService(db).BookAppointmentAsync(
                new BookAppointmentRequest(providerId, customerId, At(10), At(11), "Checkup"));

        await using (var db = fixture.CreateContext())
            await CreateService(db).RescheduleAsync(
                new RescheduleAppointmentRequest(id, At(10.5), At(11.5), customerId));

        await using (var db = fixture.CreateContext())
        {
            var saved = await db.Appointments.Include(a => a.History).SingleAsync(a => a.Id == id);

            Assert.Equal(At(10.5), saved.StartAt);
            Assert.Equal(2, saved.History.Count);
        }
    }

    [Fact]
    public async Task Book_OnlyOneSucceeds_WhenManyRequestsBookTheSameSlotAtOnce()
    {
        var (providerId, customerId) = await SeedAsync();

        async Task<Exception?> TryBookAsync()
        {
            try
            {
                await using var db = fixture.CreateContext();
                await CreateService(db).BookAppointmentAsync(
                    new BookAppointmentRequest(providerId, customerId, At(10), At(11), "Race"));
                return null;
            }
            catch (Exception ex)
            {
                return ex;
            }
        }

        var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Task.Run(TryBookAsync)));

        Assert.Equal(1, results.Count(r => r is null));
        Assert.Equal(4, results.Count(r => r is BookingOverlapException));

        await using var check = fixture.CreateContext();
        Assert.Equal(1, await check.Appointments.CountAsync(a => a.ProviderId == providerId));
    }
}