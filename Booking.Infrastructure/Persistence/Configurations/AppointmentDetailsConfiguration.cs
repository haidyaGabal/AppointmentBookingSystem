using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Booking.Application.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booking.Infrastructure.Persistence.Configurations;

public class AppointmentDetailsConfiguration : IEntityTypeConfiguration<AppointmentDetailsDto>
{
    public void Configure(EntityTypeBuilder<AppointmentDetailsDto> b)
    {
        // A view has no primary key, and EF must not create a table for it
        b.HasNoKey();
        b.ToView("vw_AppointmentDetails");

        // The database returns dates with no "Z"; mark them as UTC so the API shows them correctly
        b.Property(x => x.StartAt).HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        b.Property(x => x.EndAt).HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
    }
}