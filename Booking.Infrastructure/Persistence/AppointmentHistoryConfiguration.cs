using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Booking.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booking.Infrastructure.Persistence.Configurations;

public class AppointmentHistoryConfiguration : IEntityTypeConfiguration<AppointmentHistory>
{
    public void Configure(EntityTypeBuilder<AppointmentHistory> b)
    {
        b.ToTable("AppointmentHistories");
        b.HasKey(x => x.Id);
        b.Property(x => x.OldStatus).HasConversion<int?>();
        b.Property(x => x.NewStatus).HasConversion<int>();
        b.Property(x => x.Reason).HasMaxLength(500);

        b.HasOne(x => x.Appointment)
         .WithMany(a => a.History)
         .HasForeignKey(x => x.AppointmentId)
         .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => x.AppointmentId);
    }
}