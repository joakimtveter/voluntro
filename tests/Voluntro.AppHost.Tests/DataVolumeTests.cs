using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;

namespace Voluntro.AppHost.Tests;

/// <summary>
/// Which Postgres the AppHost describes, read from its application model without starting anything (no Docker needed).
/// </summary>
public sealed class DataVolumeTests
{
    [Fact]
    public async Task A_normal_run_keeps_the_database_in_a_volume()
    {
        var volumes = await PostgresVolumesAsync([]);

        Assert.Single(volumes);
    }

    [Fact]
    public async Task The_smoke_test_runs_Postgres_without_a_volume()
    {
        var volumes = await PostgresVolumesAsync(RunningAppHost.WithoutDataVolume);

        Assert.Empty(volumes);
    }

    private static async Task<List<ContainerMountAnnotation>> PostgresVolumesAsync(string[] args)
    {
        await using var appHost = await DistributedApplicationTestingBuilder.CreateAsync<Projects.Voluntro_AppHost>(
            args,
            TestContext.Current.CancellationToken);

        var postgres = Assert.Single(appHost.Resources, resource => resource.Name == "postgres");

        return postgres.TryGetAnnotationsOfType<ContainerMountAnnotation>(out var mounts)
            ? [.. mounts.Where(mount => mount.Type == ContainerMountType.Volume)]
            : [];
    }
}
