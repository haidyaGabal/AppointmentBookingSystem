using Booking.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Booking.Application.Interfaces;

public interface IAppointmentRepository
{
    Task<Appointment?> GetByIdAsync(Guid id, CancellationToken ct = default);

    Task<bool> HasOverlapAsync(
        Guid providerId, DateTime startUtc, DateTime endUtc,
        Guid? excludeAppointmentId = null, CancellationToken ct = default);

    Task AddAsync(Appointment appointment, CancellationToken ct = default);
}
