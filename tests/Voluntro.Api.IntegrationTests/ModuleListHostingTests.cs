using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Voluntro.BuildingBlocks.Infrastructure;
using Voluntro.Composition;

namespace Voluntro.Api.IntegrationTests;

/// <summary>
/// The API registers exactly <see cref="ModuleList.All"/>, in its order: nothing added, nothing left out. The
/// MigrationService migrates that same list, so a module only the API had would have no tables. No database needed.
/// </summary>
public sealed class ModuleListHostingTests
{
    // Program.cs itself, not VoluntroApiFactory, which adds the test modules.
    [Fact]
    public void The_api_registers_exactly_the_modules_in_ModuleList_All()
    {
        using var api = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(Environments.Production);
            builder.UseSetting("App:PublicBaseUrl", "https://voluntro.test");
            builder.UseSetting("ConnectionStrings:voluntro", "Host=localhost;Database=never_connected");
        });

        var registered = api.Services.GetServices<IModule>().Select(module => module.GetType());

        Assert.Equal(ModuleList.All.Select(module => module.GetType()), registered);
    }
}
