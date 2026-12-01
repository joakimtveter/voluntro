using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;

namespace Voluntro.AppHost.Tests;

/// <summary>
/// Which Postgres the AppHost describes, read from its application model without starting anything (no Docker needed).
/// </summary>
public sealed class DataVolumeTests
{
    // The default only shows when nothing sets the key. A machine that does (an environment variable, user secrets)
    // would otherwise fail this test with correct AppHost code, so the test is skipped there and says why.
    [Fact]
    public async Task A_normal_run_keeps_the_database_in_a_volume()
    {
        await using var appHost = await CreateAsync([]);

        var configured = appHost.Configuration[AppHostSettings.UseDataVolume];
        if (configured is not null)
        {
            Assert.Skip($"This machine sets {AppHostSettings.UseDataVolume}={configured}, so the default isn't in use.");
        }

        Assert.Single(PostgresVolumes(appHost));
    }

    [Fact]
    public async Task The_smoke_test_runs_Postgres_without_a_volume()
    {
        await using var appHost = await CreateAsync(RunningAppHost.WithoutDataVolume);

        Assert.Empty(PostgresVolumes(appHost));
    }

    private static Task<IDistributedApplicationTestingBuilder> CreateAsync(string[] args) =>
        DistributedApplicationTestingBuilder.CreateAsync<Projects.Voluntro_AppHost>(args, TestContext.Current.CancellationToken);

    private static List<ContainerMountAnnotation> PostgresVolumes(IDistributedApplicationTestingBuilder appHost)
    {
        var postgres = Assert.Single(appHost.Resources, resource => resource.Name == "postgres");

        return postgres.TryGetAnnotationsOfType<ContainerMountAnnotation>(out var mounts)
            ? [.. mounts.Where(mount => mount.Type == ContainerMountType.Volume)]
            : [];
    }
}
