using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks; 
using Booking.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booking.Infrastructure.Persistence.Configurations;

public class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> b)
    {
        b.ToTable("Appointments", t =>
            t.HasCheckConstraint("CK_Appointments_EndAfterStart", "[EndAt] > [StartAt]"));
        b.HasKey(x => x.Id);

        b.Property(x => x.StartAt).HasColumnType("datetime2");
        b.Property(x => x.EndAt).HasColumnType("datetime2");
        b.Property(x => x.Status).HasConversion<int>();
        b.Property(x => x.ServiceTitle).IsRequired().HasMaxLength(150);
        b.Property(x => x.Price).HasPrecision(10, 2);
        b.Property(x => x.Notes).HasMaxLength(1000);
        b.Property(x => x.RowVersion).IsRowVersion();

        b.HasOne(x => x.Provider)
         .WithMany(p => p.Appointments)
         .HasForeignKey(x => x.ProviderId)
         .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Customer)
         .WithMany(u => u.Appointments)
         .HasForeignKey(x => x.CustomerId)
         .OnDelete(DeleteBehavior.Restrict);

        // Composite index for the overlap check (Cancelled = 3 is excluded)
        b.HasIndex(x => new { x.ProviderId, x.StartAt, x.EndAt })
         .HasDatabaseName("IX_Appointments_Provider_TimeRange")
         .HasFilter("[Status] <> 3");

        b.HasIndex(x => x.CustomerId).HasDatabaseName("IX_Appointments_CustomerId");
    }
}
