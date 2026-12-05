using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Booking.Application.DTOs;

public record BookAppointmentRequest(
    Guid ProviderId,
    Guid CustomerId,
    DateTime StartAt,
    DateTime EndAt,
    string ServiceTitle,
    string? Notes = null);