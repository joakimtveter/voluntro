using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Voluntro.Api.IntegrationTests.Inbound;
using Voluntro.Api.IntegrationTests.Sample;
using Voluntro.BuildingBlocks.Infrastructure;
using Voluntro.Testing;

namespace Voluntro.Api.IntegrationTests;

/// <summary>
/// The API with the test-only <see cref="SampleModule"/> and <see cref="InboundModule"/>, registered through the same
/// <c>AddModule</c> path that <c>Program.cs</c> uses for real modules.
/// </summary>
public sealed class SampleApiFactory : VoluntroApiFactory
{
    protected override void AddModules(IServiceCollection services, IConfiguration configuration)
    {
        services.AddModule(new SampleModule(), configuration);
        services.AddModule(new InboundModule(), configuration);
    }
}
