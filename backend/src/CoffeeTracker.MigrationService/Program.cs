using CoffeeTracker.Infrastructure.Persistence;
using CoffeeTracker.MigrationService;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddHostedService<MigrationsWorker<ApplicationDbContext>>();

builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing.AddSource(MigrationsWorker<ApplicationDbContext>.ActivitySourceName));

builder.AddNpgsqlDbContext<ApplicationDbContext>("DefaultConnection", settings =>
{
    settings.DisableRetry = false;
    settings.CommandTimeout = 30;
});

var host = builder.Build();
host.Run();
