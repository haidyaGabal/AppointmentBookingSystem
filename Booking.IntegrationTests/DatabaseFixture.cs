using Booking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Booking.IntegrationTests;

// One database per test class, created with the real migrations
public class DatabaseFixture : IDisposable
{
    private readonly string _connectionString =
        $"Server=(localdb)\\MSSQLLocalDB;Database=AppointmentBookingTest_{Guid.NewGuid():N};Trusted_Connection=True;TrustServerCertificate=True";

    public DatabaseFixture()
    {
        using var db = CreateContext();
        db.Database.Migrate();
    }

    public AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(_connectionString).Options);

    public void Dispose()
    {
        using var db = CreateContext();
        db.Database.EnsureDeleted();
    }
}