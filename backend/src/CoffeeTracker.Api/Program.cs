using CoffeeTracker.Api.ExceptionHandlers;
using CoffeeTracker.Api.Endpoints;
using CoffeeTracker.Application;
using CoffeeTracker.Infrastructure;
using CoffeeTracker.Infrastructure.Persistence;
using Microsoft.AspNetCore.ResponseCompression;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((context, services, configuration) =>
        configuration
            .ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services));

    builder.AddServiceDefaults();

    builder.Services
        .AddApplication()
        .AddInfrastructure(builder.Configuration);

    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
    builder.Services.AddProblemDetails();
    // Let endpoint filters handle binding failures in development as well as production.
    builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
    builder.Services.AddResponseCompression(options =>
    {
        options.EnableForHttps = true;
        options.Providers.Add<ZstandardCompressionProvider>();
        options.Providers.Add<BrotliCompressionProvider>();
        options.Providers.Add<GzipCompressionProvider>();
        options.MimeTypes = ResponseCompressionDefaults.MimeTypes
            .Concat(["image/svg+xml"]);
    });

    if (builder.Environment.IsDevelopment())
    {
        builder.Services.AddCors(options =>
        {
            options.AddDefaultPolicy(policy =>
                policy.AllowAnyOrigin()
                    .AllowAnyMethod()
                    .AllowAnyHeader());
        });
    }

    var app = builder.Build();

    if (!app.Environment.IsDevelopment())
    {
        await DatabaseMigrator.MigrateAsync(app.Services);
    }

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
        app.UseCors();
    }

    app.UseExceptionHandler();
    app.UseResponseCompression();
    app.UseStatusCodePages(async context =>
    {
        // Malformed request bodies can fail before the endpoint filter runs.
        var http = context.HttpContext;
        if (http.Response.StatusCode == StatusCodes.Status400BadRequest &&
            http.Request.Path.StartsWithSegments("/api"))
        {
            await Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid request.",
                detail: "Check the request body and the format of its fields.",
                extensions: new Dictionary<string, object?> { ["traceId"] = http.TraceIdentifier })
                .ExecuteAsync(http);
        }
    });

    var webRoot = app.Environment.WebRootPath;
    var spaIndex = string.IsNullOrEmpty(webRoot)
        ? null
        : Path.Combine(webRoot, "index.html");

    if (spaIndex is not null && File.Exists(spaIndex))
    {
        app.UseDefaultFiles();
        app.UseStaticFiles(new StaticFileOptions
        {
            OnPrepareResponse = ctx =>
            {
                if (ctx.Context.Request.Path.StartsWithSegments("/assets"))
                {
                    ctx.Context.Response.Headers.CacheControl =
                        "public, max-age=31536000, immutable";
                }
            }
        });
    }

    app.UseSerilogRequestLogging();
    app.MapDefaultEndpoints();
    app.MapAccessoryEndpoints();
    app.MapBrewerEndpoints();
    app.MapGrinderEndpoints();
    app.MapRoasterEndpoints();
    app.MapBeanEndpoints();
    app.MapCountryEndpoints();
    app.MapFlavorNoteEndpoints();
    app.MapRecipeEndpoints();
    app.MapFeatureEndpoints();
    app.MapBrewLogEndpoints();
    app.MapStatsEndpoints();

    if (spaIndex is not null && File.Exists(spaIndex))
    {
        app.MapFallbackToFile("index.html");
    }

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program;
