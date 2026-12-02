using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Voluntro.BuildingBlocks.Application;
using Voluntro.Platform.Application.Organizations;
using Voluntro.Platform.Domain;
using Voluntro.Platform.Domain.Organizations;
using Voluntro.Platform.Infrastructure.Persistence;
using Voluntro.Platform.IntegrationTests.Database;
using Voluntro.SharedKernel;

namespace Voluntro.Platform.IntegrationTests;

/// <summary>
/// <see cref="CreateOrganization"/> through the decorated pipeline the API registers (validation, then the
/// transaction, then the handler), each command in a scope of its own as Setup's request would be.
/// </summary>
public sealed class CreateOrganizationTests(PlatformDatabase database) : DatabaseTests(database)
{
    [Fact]
    public async Task Creating_saves_the_Organization()
    {
        var ct = TestContext.Current.CancellationToken;

        var result = await CreateAsync(new CreateOrganization("  Menigheten ", "Men.", Locale.En));

        await using var scope = CreateScope();
        var saved = await Db(scope).Organizations.SingleAsync(ct);
        Assert.Equal(result.Value, saved.Id);
        Assert.Equal("Menigheten", saved.Name);
        Assert.Equal("Men.", saved.ShortName);
        Assert.Equal(Locale.En, saved.Localization.DefaultLocale);
    }

    [Fact]
    public async Task Creating_a_second_Organization_is_a_conflict()
    {
        var ct = TestContext.Current.CancellationToken;
        var first = await CreateAsync(new CreateOrganization("Menigheten", null, Locale.Nb));

        var second = await CreateAsync(new CreateOrganization("Den andre", null, Locale.Nb));

        Assert.Equal(OrganizationErrors.AlreadyExists, second.Error);
        await using var scope = CreateScope();
        var saved = await Db(scope).Organizations.SingleAsync(ct);
        Assert.Equal(first.Value, saved.Id);
    }

    [Fact]
    public async Task An_invalid_command_is_rejected_before_anything_is_saved()
    {
        var ct = TestContext.Current.CancellationToken;

        var result = await CreateAsync(new CreateOrganization("   ", null, null));

        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(
            [new FieldError("name", FieldErrorCodes.Required), new FieldError("defaultLocale", FieldErrorCodes.Required)],
            error.Errors);
        await using var scope = CreateScope();
        Assert.False(await Db(scope).Organizations.AnyAsync(ct));
    }

    private async Task<Result<OrganizationId>> CreateAsync(CreateOrganization command)
    {
        await using var scope = CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<CreateOrganization, OrganizationId>>();

        return await handler.HandleAsync(command, TestContext.Current.CancellationToken);
    }

    private static PlatformDbContext Db(AsyncServiceScope scope) => scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
}
