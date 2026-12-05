using Booking.Application.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace Booking.Application.Interfaces;

public interface IAppointmentService
{
    Task<Guid> BookAppointmentAsync(BookAppointmentRequest request, CancellationToken ct = default);
}
