using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Voluntro.BuildingBlocks.Application;
using Voluntro.BuildingBlocks.Infrastructure.Outbox;

namespace Voluntro.Testing;

/// <summary>
/// Hosts Voluntro.Api in memory, as production runs it, with every module in <c>ModuleList.All</c>. A test project
/// derives from it to add test-only modules (<see cref="AddModules"/>) or to keep the host's real
/// <see cref="IModuleActivation"/> (<see cref="UseRealModuleActivation"/>).
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Every module is enabled: the host's <see cref="IModuleActivation"/> is replaced with an all-enabled one, so a
/// test isn't gated by whichever modules happen to be enabled in its database. A test disables modules by registering
/// <see cref="DisabledModules"/> on top (<c>WithWebHostBuilder</c> runs after this factory's configuration).</item>
/// <item>The outbox isn't delivered or cleaned up in the background; tests call the processors themselves.</item>
/// </list>
/// </remarks>
public class VoluntroApiFactory : WebApplicationFactory<Program>
{
    // Npgsql only connects when a query runs, so tests that never touch the database don't need it to exist.
    private const string UnusedDatabase = "Host=localhost;Database=voluntro_tests;Username=test;Password=test";

    /// <summary>
    /// The database the API connects to. The default is never connected to; <see cref="Database.PostgresDatabase{TApi}"/>
    /// points it at a real one.
    /// </summary>
    public string ConnectionString { get; init; } = UnusedDatabase;

    /// <summary>
    /// True keeps the host's own <see cref="IModuleActivation"/> (Platform's), so a test can enable or disable a module
    /// and see the module gate follow. False, the default, replaces it with one that enables every module.
    /// </summary>
    protected virtual bool UseRealModuleActivation => false;

    /// <summary>
    /// Adds the test project's own modules, with <c>services.AddModule(...)</c>: the same path <c>Program.cs</c> uses
    /// for real modules. Runs after <c>Program.cs</c> has registered its services.
    /// </summary>
    protected virtual void AddModules(IServiceCollection services, IConfiguration configuration)
    {
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        // Run as production does, so Development-only behaviour can't make a test pass by accident.
        builder.UseEnvironment(Environments.Production);

        // Settings Program.cs needs at startup. UseSetting values are visible while Program.cs runs.
        builder.UseSetting("App:PublicBaseUrl", "https://voluntro.test");
        builder.UseSetting("ConnectionStrings:voluntro", ConnectionString);

        // Runs after Program.cs has registered its own services, and before a test's WithWebHostBuilder callbacks.
        builder.ConfigureServices((context, services) =>
        {
            AddModules(services, context.Configuration);

            if (!UseRealModuleActivation)
            {
                services.Replace(ServiceDescriptor.Singleton<IModuleActivation>(new DisabledModules()));
            }

            // Tests deliver and clean up the outbox themselves, by calling OutboxProcessor<TContext>.ProcessPendingAsync
            // and OutboxCleanup.CleanUpAsync, so nothing happens behind a test's back. Everything else stays registered.
            foreach (var loop in new[] { typeof(OutboxProcessingService), typeof(OutboxCleanupService) })
            {
                services.Remove(services.Single(descriptor => descriptor.ImplementationType == loop));
            }
        });
    }
}
