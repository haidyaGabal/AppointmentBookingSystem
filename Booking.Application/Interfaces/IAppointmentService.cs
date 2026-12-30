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
    Task ConfirmAsync(Guid appointmentId, Guid changedByUserId, CancellationToken ct = default);
    Task RescheduleAsync(RescheduleAppointmentRequest request, CancellationToken ct = default);
    Task CancelAsync(Guid appointmentId, Guid changedByUserId, string? reason = null, CancellationToken ct = default);
}