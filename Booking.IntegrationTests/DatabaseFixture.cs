using Booking.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Booking.IntegrationTests;

// One database per test class, created with the real migrations
public class DatabaseFixture : IDisposable
{
    private readonly string _connectionString = BuildConnectionString();

    public DatabaseFixture()
    {
        using var db = CreateContext();
        db.Database.Migrate();
    }

    // TEST_SQL_CONNECTION = server connection WITHOUT a database name.
    // If it is not set, the tests use LocalDB on your computer.
    private static string BuildConnectionString()
    {
        var server = Environment.GetEnvironmentVariable("TEST_SQL_CONNECTION")
            ?? "Server=(localdb)\\MSSQLLocalDB;Trusted_Connection=True;TrustServerCertificate=True";

        var builder = new SqlConnectionStringBuilder(server)
        {
            InitialCatalog = $"AppointmentBookingTest_{Guid.NewGuid():N}"
        };

        return builder.ConnectionString;
    }

    public AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(_connectionString).Options);

    public void Dispose()
    {
        using var db = CreateContext();
        db.Database.EnsureDeleted();
    }
}