using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Booking.Domain.Enums;

namespace Booking.Application.DTOs;

public record AppointmentSearch(
    Guid? ProviderId = null,
    Guid? CustomerId = null,
    DateTime? From = null,       // UTC
    DateTime? To = null,         // UTC
    AppointmentStatus? Status = null,
    int Page = 1,
    int PageSize = 20);
