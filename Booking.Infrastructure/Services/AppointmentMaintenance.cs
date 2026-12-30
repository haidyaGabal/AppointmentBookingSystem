using System.Data;
using Booking.Application.Interfaces;
using Booking.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Booking.Infrastructure.Services;

public class AppointmentMaintenance(AppDbContext db) : IAppointmentMaintenance
{
    public async Task<int> CompleteExpiredAppointmentsAsync(CancellationToken ct = default)
    {
        var completed = new SqlParameter("@completed", SqlDbType.Int) { Direction = ParameterDirection.Output };

        await db.Database.ExecuteSqlRawAsync(
            "EXEC dbo.sp_CompleteExpiredAppointments @completed OUTPUT",
            new object[] { completed }, ct);

        return (int)completed.Value;
    }
}