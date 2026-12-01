using Microsoft.Extensions.Configuration;
using Voluntro.AppHost;

var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres");

// The dev database survives restarts in a volume. The smoke test passes --Voluntro:UseDataVolume=false, so a test run
// (on a feature branch, say) gets a throwaway database and never migrates the dev one.
if (builder.Configuration.GetValue(AppHostSettings.UseDataVolume, defaultValue: true))
{
    postgres.WithDataVolume();
}

var database = postgres.AddDatabase("voluntro");

// Applies every module's migrations, then exits. The API never migrates.
var migrations = builder.AddDotnetProject("migrations", "../Voluntro.MigrationService/Voluntro.MigrationService.csproj")
    .WithReference(database)
    .WaitFor(database);

// Starts only after the migrations have finished with exit code 0.
var api = builder.AddDotnetProject("api", "../Voluntro.Api/Voluntro.Api.csproj")
    .WithReference(database)
    .WaitFor(database)
    .WaitForCompletion(migrations)
    .WithHttpHealthCheck("/health/ready");

// Until the web app exists, users reach Voluntro through the API's own address.
// Point this at the web endpoint once web is added to the AppHost.
api.WithEnvironment("App__PublicBaseUrl", api.GetEndpoint("http"));

builder.Build().Run();
