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

    /// <summary>
    /// Starts a transaction and locks this provider's calendar until SaveChangesAsync (commit)
    /// or until the scope ends without saving (rollback).
    /// </summary>
    Task LockProviderAsync(Guid providerId, CancellationToken ct = default);

    Task<int> SaveChangesAsync(CancellationToken ct = default);
}