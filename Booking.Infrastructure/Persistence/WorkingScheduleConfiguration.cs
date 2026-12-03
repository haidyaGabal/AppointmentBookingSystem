using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Booking.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booking.Infrastructure.Persistence.Configurations;

public class WorkingScheduleConfiguration : IEntityTypeConfiguration<WorkingSchedule>
{
    public void Configure(EntityTypeBuilder<WorkingSchedule> b)
    {
        b.ToTable("WorkingSchedules", t =>
            t.HasCheckConstraint("CK_WorkingSchedules_EndAfterStart", "[EndTime] > [StartTime]"));
        b.HasKey(x => x.Id);
        b.Property(x => x.DayOfWeek).HasConversion<int>();

        b.HasOne(x => x.Provider)
         .WithMany(p => p.WorkingSchedules)
         .HasForeignKey(x => x.ProviderId)
         .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(x => new { x.ProviderId, x.DayOfWeek })
         .HasDatabaseName("IX_WorkingSchedules_Provider_Day");
    }
}