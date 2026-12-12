using Booking.Application.DTOs;
using Booking.Domain.Common;
using Booking.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using ServiceProvider = Booking.Domain.Entities.ServiceProvider;

namespace Booking.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<ApplicationUser> Users => Set<ApplicationUser>();
    public DbSet<ServiceProvider> ServiceProviders => Set<ServiceProvider>();
    public DbSet<WorkingSchedule> WorkingSchedules => Set<WorkingSchedule>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<AppointmentHistory> AppointmentHistories => Set<AppointmentHistory>();
    public DbSet<NotificationLog> NotificationLogs => Set<NotificationLog>();

    // Read model: backed by the SQL view vw_AppointmentDetails
    public DbSet<AppointmentDetailsDto> AppointmentDetails => Set<AppointmentDetailsDto>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Ids are generated in code (BaseEntity), never by the database
        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                     .Where(e => typeof(BaseEntity).IsAssignableFrom(e.ClrType)))
        {
            modelBuilder.Entity(entityType.ClrType)
                .Property(nameof(BaseEntity.Id))
                .ValueGeneratedNever();
        }
    }
}