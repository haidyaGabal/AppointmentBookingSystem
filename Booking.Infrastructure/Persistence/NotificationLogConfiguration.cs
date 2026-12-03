using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Booking.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booking.Infrastructure.Persistence.Configurations;

public class NotificationLogConfiguration : IEntityTypeConfiguration<NotificationLog>
{
    public void Configure(EntityTypeBuilder<NotificationLog> b)
    {
        b.ToTable("NotificationLogs");
        b.HasKey(x => x.Id);
        b.Property(x => x.Channel).HasConversion<int>();
        b.Property(x => x.Recipient).IsRequired().HasMaxLength(150);
        b.Property(x => x.EventType).IsRequired().HasMaxLength(50);
        b.Property(x => x.Error).HasMaxLength(1000);

        b.HasOne(x => x.Appointment)
         .WithMany(a => a.Notifications)
         .HasForeignKey(x => x.AppointmentId)
         .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => x.AppointmentId);
    }
}