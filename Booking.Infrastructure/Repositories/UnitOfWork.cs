using System.Data;
using Booking.Application.Interfaces;
using Booking.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Booking.Infrastructure.Repositories;

public class UnitOfWork(
    AppDbContext db,
    IAppointmentRepository appointments,
    IProviderRepository providers) : IUnitOfWork
{
    private IDbContextTransaction? _transaction;

    public IAppointmentRepository Appointments => appointments;
    public IProviderRepository Providers => providers;

    public async Task LockProviderAsync(Guid providerId, CancellationToken ct = default)
    {
        _transaction ??= await db.Database.BeginTransactionAsync(ct);

        var result = new SqlParameter("@result", SqlDbType.Int) { Direction = ParameterDirection.Output };
        var resource = new SqlParameter("@resource", $"provider:{providerId}");

        await db.Database.ExecuteSqlRawAsync(
            "EXEC @result = sp_getapplock @Resource = @resource, @LockMode = 'Exclusive', " +
            "@LockOwner = 'Transaction', @LockTimeout = 10000",
            new object[] { result, resource }, ct);

        // 0 or 1 = lock acquired, negative = timeout / deadlock / error
        if ((int)result.Value < 0)
            throw new InvalidOperationException("Could not lock the provider's calendar. Please try again.");
    }

    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        var rows = await db.SaveChangesAsync(ct);

        if (_transaction is not null)
        {
            await _transaction.CommitAsync(ct);   // commit also releases the lock
            await _transaction.DisposeAsync();
            _transaction = null;
        }

        return rows;
    }
}