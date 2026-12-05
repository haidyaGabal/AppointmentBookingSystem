using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Booking.Application.Interfaces;

public interface IUnitOfWork
{
    IAppointmentRepository Appointments { get; }
    IProviderRepository Providers { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}