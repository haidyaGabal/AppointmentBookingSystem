using Booking.Application.Interfaces;
using Booking.Infrastructure.Persistence;

namespace Booking.Infrastructure.Repositories;

public class UnitOfWork(
    AppDbContext db,
    IAppointmentRepository appointments,
    IProviderRepository providers) : IUnitOfWork
{
    public IAppointmentRepository Appointments => appointments;
    public IProviderRepository Providers => providers;

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}