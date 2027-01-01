using Booking.Application.Interfaces;
using Booking.Infrastructure.Persistence;
using Booking.Infrastructure.Repositories;
using Booking.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Booking.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, string connectionString, string? redisConnectionString = null)
    {
        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));

        // Distributed cache: Redis when an address is configured, otherwise an in-memory fallback
        if (string.IsNullOrWhiteSpace(redisConnectionString))
        {
            services.AddDistributedMemoryCache();
        }
        else
        {
            services.AddStackExchangeRedisCache(options =>
            {
                var config = ConfigurationOptions.Parse(redisConnectionString);
                config.AbortOnConnectFail = false;                // start even if Redis is not up yet
                config.ConnectTimeout = 2000;
                config.AsyncTimeout = 1000;                       // a slow Redis must not slow down bookings
                config.BacklogPolicy = BacklogPolicy.FailFast;    // when Redis is down, fail at once (then use the database)

                options.ConfigurationOptions = config;
                options.InstanceName = "booking:";                // keys look like booking:provider:<id>
            });
        }

        services.AddScoped<IAppointmentRepository, AppointmentRepository>();

        // IProviderRepository = the cached decorator, wrapping the real repository
        services.AddScoped<ProviderRepository>();
        services.AddScoped<CachedProviderRepository>();
        services.AddScoped<IProviderRepository>(sp => sp.GetRequiredService<CachedProviderRepository>());
        services.AddScoped<IProviderCache>(sp => sp.GetRequiredService<CachedProviderRepository>());

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IAppointmentQueries, AppointmentQueries>();
        services.AddScoped<IAppointmentMaintenance, AppointmentMaintenance>();
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

        return services;
    }
}