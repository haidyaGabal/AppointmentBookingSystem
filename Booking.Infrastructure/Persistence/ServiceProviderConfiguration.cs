using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServiceProvider = Booking.Domain.Entities.ServiceProvider;

namespace Booking.Infrastructure.Persistence.Configurations;

public class ServiceProviderConfiguration : IEntityTypeConfiguration<ServiceProvider>
{
    public void Configure(EntityTypeBuilder<ServiceProvider> b)
    {
        b.ToTable("ServiceProviders");
        b.HasKey(x => x.Id);
        b.Property(x => x.Specialty).IsRequired().HasMaxLength(200);
        b.Property(x => x.Bio).HasMaxLength(1000);
        b.Property(x => x.HourlyRate).HasPrecision(10, 2);
        b.Property(x => x.TimeZoneId).IsRequired().HasMaxLength(100);

        b.HasOne(x => x.User)
         .WithOne(u => u.ServiceProvider)
         .HasForeignKey<ServiceProvider>(x => x.UserId)
         .OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.UserId).IsUnique();
    }
}