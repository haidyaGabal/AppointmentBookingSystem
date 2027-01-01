using Booking.API.Handlers;
using Booking.Application.Interfaces;
using Booking.Application.Services;
using Booking.Infrastructure;
using Booking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using Serilog;

// A small logger for the startup phase, so startup errors are logged too
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((context, services, configuration) =>
    {
        configuration
            .ReadFrom.Configuration(context.Configuration)   // levels from appsettings
            .ReadFrom.Services(services)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("Application", "AppointmentBooking.API")
            .WriteTo.Console();

        // Seq is optional: it is only used when a URL is configured
        var seqUrl = context.Configuration["Seq:ServerUrl"];
        if (!string.IsNullOrWhiteSpace(seqUrl))
            configuration.WriteTo.Seq(seqUrl);
    });

    builder.Services.AddControllers();
    builder.Services.AddOpenApi();
    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
    builder.Services.AddInfrastructure(
        builder.Configuration.GetConnectionString("DefaultConnection")!,
        builder.Configuration.GetConnectionString("Redis"));
    builder.Services.AddScoped<IAppointmentService, AppointmentService>();
    builder.Services.AddScoped<IProviderService, ProviderService>();
    builder.Services.AddHostedService<Booking.API.Workers.CompleteExpiredAppointmentsWorker>();

    var app = builder.Build();

    // One summary line per request (method, path, status, duration).
    // It sits BEFORE the exception handler, so it sees the final status (409, 404...)
    app.UseSerilogRequestLogging();
    app.UseExceptionHandler();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
        app.MapScalarApiReference();
    }

    var migrateOnStartup = app.Configuration.GetValue<bool>("Database:MigrateOnStartup");
    var seedDemoData = app.Configuration.GetValue<bool>("Database:SeedDemoData");

    if (migrateOnStartup || seedDemoData)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (migrateOnStartup) await db.Database.MigrateAsync();
        if (seedDemoData) await DbSeeder.SeedAsync(db);
    }

    app.UseHttpsRedirection();
    app.MapControllers();

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}