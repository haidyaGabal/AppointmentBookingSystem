using Booking.Application.Interfaces;

namespace Booking.API.Workers;

public class CompleteExpiredAppointmentsWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<CompleteExpiredAppointmentsWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        try
        {
            do
            {
                await RunOnceAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // application is shutting down
        }
    }

    private async Task RunOnceAsync(CancellationToken ct)
    {
        try
        {
            // The worker lives forever, so it creates a new scope for each run
            using var scope = scopeFactory.CreateScope();
            var maintenance = scope.ServiceProvider.GetRequiredService<IAppointmentMaintenance>();

            var count = await maintenance.CompleteExpiredAppointmentsAsync(ct);

            if (count > 0)
                logger.LogInformation("Completed {Count} expired appointment(s)", count);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Failed to complete expired appointments");
        }
    }
}