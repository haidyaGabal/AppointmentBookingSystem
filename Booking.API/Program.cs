using Booking.API.Handlers;
using Booking.Application.Interfaces;
using Booking.Application.Services;
using Booking.Infrastructure;
using Booking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("DefaultConnection")!);
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddHostedService<Booking.API.Workers.CompleteExpiredAppointmentsWorker>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

// Both settings are false unless turned on in configuration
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