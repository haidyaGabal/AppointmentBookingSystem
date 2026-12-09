using Booking.Domain.Entities;
using Booking.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using ServiceProvider = Booking.Domain.Entities.ServiceProvider;

namespace Booking.Infrastructure.Persistence;

public static class DbSeeder
{
    public static readonly Guid CustomerId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    public static readonly Guid ProviderUserId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    public static readonly Guid ProviderId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Users.AnyAsync()) return;

        var customer = new ApplicationUser
        {
            Id = CustomerId,
            FullName = "Demo Customer",
            Email = "customer@demo.com",
            Role = UserRole.Customer
        };
        var providerUser = new ApplicationUser
        {
            Id = ProviderUserId,
            FullName = "Dr. Demo Provider",
            Email = "provider@demo.com",
            Role = UserRole.Provider
        };
        var provider = new ServiceProvider
        {
            Id = ProviderId,
            UserId = ProviderUserId,
            Specialty = "General Dentistry",
            SlotDurationMinutes = 30,
            HourlyRate = 200,
            TimeZoneId = "Africa/Cairo"
        };

        // Works Sunday to Thursday, 09:00 - 17:00 (Cairo time)
        foreach (var day in new[] { DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday })
        {
            provider.WorkingSchedules.Add(new WorkingSchedule
            {
                ProviderId = ProviderId,
                DayOfWeek = day,
                StartTime = new TimeOnly(9, 0),
                EndTime = new TimeOnly(17, 0)
            });
        }

        db.AddRange(customer, providerUser, provider);
        await db.SaveChangesAsync();
    }
}