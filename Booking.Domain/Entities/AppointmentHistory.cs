using Booking.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Booking.Domain.Enums;

namespace Booking.Domain.Entities;

public class AppointmentHistory : BaseEntity
{
    public Guid AppointmentId { get; set; }
    public AppointmentStatus? OldStatus { get; set; }
    public AppointmentStatus NewStatus { get; set; }
    public Guid? ChangedByUserId { get; set; }
    public string? Reason { get; set; }

    public Appointment Appointment { get; set; } = null!;
}
