using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Voluntro.Api.IntegrationTests.Database;
using Voluntro.Api.IntegrationTests.Sample;
using Voluntro.Api.IntegrationTests.Sample.Persistence;
using Voluntro.BuildingBlocks.Application;
using Voluntro.SharedKernel;

namespace Voluntro.Api.IntegrationTests;

/// <summary>
/// A save that breaks a unique constraint is an expected failure, 409 <c>common.already_exists</c>, not a 500 (#18).
/// <see cref="CreateSampleCustomer"/> doesn't check for a duplicate name first, so the index on <c>customers.name</c>
/// is what catches it, as it would when two requests race past a real handler's check.
/// </summary>
public sealed class UniqueViolationTests(PostgresDatabase database) : DatabaseTests(database)
{
    private const string Name = "Kari Nordmann";

    // Everything the scope tracked goes in the same save, so the order the command didn't create is lost with it.
    [Fact]
    public async Task A_command_that_breaks_a_unique_constraint_is_already_exists_and_persists_nothing()
    {
        var ct = TestContext.Current.CancellationToken;
        await SaveAsync<SampleDbContext>(SampleCustomer.Create(Name));

        await using var scope = CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SampleDbContext>();
        db.Orders.Add(SampleOrder.Create(Name, note: null));
        var create = scope.ServiceProvider.GetRequiredService<ICommandHandler<CreateSampleCustomer, SampleCustomerId>>();

        var result = await create.HandleAsync(new CreateSampleCustomer(Name), ct);

        Assert.Equal(CommonErrors.AlreadyExists, result.Error);
        Assert.Empty(db.ChangeTracker.Entries());
        Assert.Equal(1, await CountAsync(db => db.Customers));
        Assert.Equal(0, await CountAsync(db => db.Orders));
    }

    [Fact]
    public async Task A_unique_value_not_taken_yet_is_saved()
    {
        var ct = TestContext.Current.CancellationToken;
        await SaveAsync<SampleDbContext>(SampleCustomer.Create(Name));

        await using var scope = CreateScope();
        var create = scope.ServiceProvider.GetRequiredService<ICommandHandler<CreateSampleCustomer, SampleCustomerId>>();
        var result = await create.HandleAsync(new CreateSampleCustomer("Per Hansen"), ct);

        Assert.False(result.IsFailure);
        Assert.Equal(2, await CountAsync(db => db.Customers));
    }

    // The constraint tells a developer which rule was broken; the duplicate value may be personal data.
    [Fact]
    public async Task A_broken_unique_constraint_is_logged_by_name_without_the_value()
    {
        var ct = TestContext.Current.CancellationToken;
        var logs = new LogCapture();
        using var api = Api.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.AddSingleton<ILoggerProvider>(logs)));
        await SaveAsync<SampleDbContext>(SampleCustomer.Create(Name));

        await using var scope = api.Services.CreateAsyncScope();
        var create = scope.ServiceProvider.GetRequiredService<ICommandHandler<CreateSampleCustomer, SampleCustomerId>>();
        var result = await create.HandleAsync(new CreateSampleCustomer(Name), ct);

        Assert.Equal(CommonErrors.AlreadyExists, result.Error);
        // Only our own line: EF Core's and Npgsql's logs show the parameters here because the harness turns on
        // sensitive data logging, which a host never does.
        var message = Assert.Single(logs.Messages, message => message.Contains("answered common.already_exists", StringComparison.Ordinal));
        Assert.Contains("ix_customers_name", message, StringComparison.Ordinal);
        Assert.Contains("sample.customers", message, StringComparison.Ordinal);
        Assert.DoesNotContain(Name, message, StringComparison.Ordinal);
    }

    // Only a unique violation is an expected failure. A value too long for its column is a bug the validator should
    // have caught, so it still throws and the request ends with a 500.
    [Fact]
    public async Task Any_other_database_error_still_throws()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var scope = CreateScope();
        scope.ServiceProvider.GetRequiredService<SampleDbContext>().Customers
            .Add(SampleCustomer.Create(new string('x', CreateSampleCustomerValidator.NameMaxLength + 1)));
        var unitOfWork = scope.ServiceProvider.GetRequiredKeyedService<IUnitOfWork>(typeof(SampleDbContext));

        await Assert.ThrowsAsync<DbUpdateException>(() => unitOfWork.SaveChangesAsync(ct));
    }

    private async Task<int> CountAsync<T>(Func<SampleDbContext, IQueryable<T>> set)
    {
        await using var scope = CreateScope();
        return await set(scope.ServiceProvider.GetRequiredService<SampleDbContext>())
            .CountAsync(TestContext.Current.CancellationToken);
    }
}
