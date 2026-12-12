using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Booking.Application.Interfaces;

public interface IAppointmentMaintenance
{
    /// <summary>Marks confirmed appointments that already ended as Completed. Returns how many.</summary>
    Task<int> CompleteExpiredAppointmentsAsync(CancellationToken ct = default);
}