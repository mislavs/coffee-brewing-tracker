var builder = DistributedApplication.CreateBuilder(args);

var pgPassword = builder.AddParameter("postgres-db-password", secret: true);

var postgres = builder.AddPostgres("postgres-db", password: pgPassword)
    .WithImageTag("17.6")
    .WithDataVolume()
    .WithPgWeb(resource => resource.WithUrlForEndpoint("http", u => u.DisplayText = "PG Web"))
    .WithLifetime(ContainerLifetime.Persistent);

var appDb = postgres.AddDatabase("coffee-brewing-db");

var migrations = builder.AddDotnetProject("migrations", "../CoffeeTracker.MigrationService/CoffeeTracker.MigrationService.csproj")
    .WithReference(appDb, "DefaultConnection")
    .WaitFor(appDb);

var api = builder.AddDotnetProject("api", "../CoffeeTracker.Api/CoffeeTracker.Api.csproj")
    .WithReference(appDb, "DefaultConnection")
    .WaitFor(migrations)
    .WithHttpHealthCheck("/health")
    .WithEnvironment("OTEL_INSTRUMENTATION_GENAI_CAPTURE_MESSAGE_CONTENT", "true");

builder.AddViteApp("frontend", "../../../frontend")
    .WithReference(api)
    .WithExternalHttpEndpoints()
    .WithEnvironment("VITE_API_URL", api.GetEndpoint("http"));

builder.Build().Run();
