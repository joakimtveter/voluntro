using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Voluntro.BuildingBlocks.Application;

namespace Voluntro.Api.IntegrationTests;

/// <summary>
/// The harness enables every module by default, so a test isn't gated by whatever its database says; a test can still
/// disable modules, and a test project can keep the host's own <see cref="IModuleActivation"/> (Platform's tests do).
/// </summary>
public sealed class ModuleActivationHarnessTests
{
    [Fact]
    public void The_harness_enables_every_module_by_default()
    {
        using var api = new SampleApiFactory();

        var activation = api.Services.GetRequiredService<IModuleActivation>();

        Assert.IsType<DisabledModules>(activation);
        Assert.True(activation.IsEnabled("sample"));
        Assert.True(activation.IsEnabled("any-module"));
    }

    [Fact]
    public void A_test_can_disable_modules_on_top_of_the_default()
    {
        using var api = new SampleApiFactory();
        using var disabled = api.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.AddSingleton<IModuleActivation>(new DisabledModules("sample"))));

        var activation = disabled.Services.GetRequiredService<IModuleActivation>();

        Assert.False(activation.IsEnabled("sample"));
        Assert.True(activation.IsEnabled("inbound"));
    }

    [Fact]
    public void A_factory_can_keep_the_hosts_own_module_activation()
    {
        // Program.cs itself, without the harness's configuration.
        using var host = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(Environments.Production);
            builder.UseSetting("App:PublicBaseUrl", "https://voluntro.test");
            builder.UseSetting("ConnectionStrings:voluntro", "Host=localhost;Database=never_connected");
        });
        using var api = new RealActivationApiFactory();

        var expected = host.Services.GetRequiredService<IModuleActivation>().GetType();

        Assert.IsNotType<DisabledModules>(api.Services.GetRequiredService<IModuleActivation>());
        Assert.Equal(expected, api.Services.GetRequiredService<IModuleActivation>().GetType());
    }

    private sealed class RealActivationApiFactory : VoluntroApiFactory
    {
        protected override bool UseRealModuleActivation => true;
    }
}
