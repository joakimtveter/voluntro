using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Voluntro.Testing.Database;

/// <summary>
/// Base class for every test that touches the database. It empties the module tables <em>before</em> each test, so
/// every test starts clean and a failed test's rows stay for inspection until the next one starts.
/// </summary>
/// <remarks>
/// xUnit finds collection definitions only in the test assembly, so each test project declares its own
/// <see cref="PostgresDatabase{TApi}"/> subclass (e.g. <c>SampleDatabase : PostgresDatabase&lt;SampleApiFactory&gt;</c>),
/// its own database collection over that subclass (<c>ICollectionFixture&lt;SampleDatabase&gt;</c>), and its own
/// abstract <c>DatabaseTests</c> that takes the subclass, derives from this one and carries
/// <c>[Collection&lt;DatabaseCollection&gt;]</c>. Tests derive from that and take the subclass too, so a database test
/// can't run outside the collection (whose tests run one at a time) or skip the reset.
/// </remarks>
/// <typeparam name="TApi">The test project's API: <see cref="VoluntroApiFactory"/>, or its subclass.</typeparam>
public abstract class DatabaseTests<TApi>(PostgresDatabase<TApi> database) : IAsyncLifetime
    where TApi : VoluntroApiFactory, new()
{
    /// <summary>The API, connected to the test database.</summary>
    protected TApi Api => database.Api;

    public async ValueTask InitializeAsync() => await database.ResetAsync(TestContext.Current.CancellationToken);

    public ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        return ValueTask.CompletedTask;
    }

    /// <summary>A scope of its own, as one request would get; resolve a DbContext from it.</summary>
    protected AsyncServiceScope CreateScope() => Api.Services.CreateAsyncScope();

    /// <summary>Adds the entities and saves them in a scope of their own, as an earlier request would have.</summary>
    protected async Task SaveAsync<TContext>(params object[] entities)
        where TContext : DbContext
    {
        await using var scope = CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<TContext>();

        context.AddRange(entities);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }
}
