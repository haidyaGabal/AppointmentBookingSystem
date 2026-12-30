using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Booking.Application.DTOs;

namespace Booking.Application.Interfaces;

public interface IAppointmentQueries
{
    Task<AppointmentDetailsDto?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<AppointmentDetailsDto>> SearchAsync(AppointmentSearch filter, CancellationToken ct = default);
}
