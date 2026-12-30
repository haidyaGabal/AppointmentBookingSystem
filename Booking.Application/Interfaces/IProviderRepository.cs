using Booking.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;



namespace Booking.Application.Interfaces;

public interface IProviderRepository
{
    Task<Booking.Domain.Entities.ServiceProvider?> GetWithSchedulesAsync(Guid providerId, CancellationToken ct = default);
}
