using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Booking.Application.DTOs;

public record RescheduleAppointmentRequest(
    Guid AppointmentId,
    DateTime NewStartAt,   // UTC
    DateTime NewEndAt,     // UTC
    Guid ChangedByUserId,
    string? Reason = null);
