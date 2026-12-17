using Microsoft.EntityFrameworkCore;
using Voluntro.BuildingBlocks.Application;
using Voluntro.Platform.Domain;
using Voluntro.Platform.Domain.Organizations;
using Voluntro.SharedKernel;

namespace Voluntro.Platform.Application.Organizations;

/// <summary>
/// Creates the Organization. No endpoint of its own: Setup (M1.3) calls it. The rest of the profile and the
/// localization are set later, from the settings pages.
/// </summary>
/// <param name="DefaultLocale">Nullable, so a missing value is <c>required</c> rather than a silent <see cref="Locale.Nb"/>.</param>
public sealed record CreateOrganization(string Name, string? ShortName, Locale? DefaultLocale);

public sealed class CreateOrganizationValidator : IValidator<CreateOrganization>
{
    public IReadOnlyList<FieldError> Validate(CreateOrganization instance)
    {
        ArgumentNullException.ThrowIfNull(instance);

        var errors = new List<FieldError>();

        errors.AddNameErrors(instance.Name, instance.ShortName);

        if (instance.DefaultLocale is not { } defaultLocale)
        {
            errors.Add(new FieldError("defaultLocale", FieldErrorCodes.Required));
        }
        else if (!Enum.IsDefined(defaultLocale))
        {
            // What model binding answers for an unknown enum name over HTTP; here for a caller in code.
            errors.Add(new FieldError("defaultLocale", FieldErrorCodes.InvalidValue));
        }

        return errors;
    }
}

public sealed class CreateOrganizationHandler(IPlatformDbContext db) : ICommandHandler<CreateOrganization, OrganizationId>
{
    public async Task<Result<OrganizationId>> HandleAsync(CreateOrganization command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        // Checked first for a code of our own. Two creates racing past this both reach the save, where the singleton
        // index stops the second with common.already_exists.
        if (await db.Organizations.AnyAsync(cancellationToken))
        {
            return OrganizationErrors.AlreadyExists;
        }

        // The validator has made sure there is a locale. Were it missing anyway, default(Locale) is not a locale, so
        // the domain would reject it rather than pick one.
        var organization = Organization.Create(command.Name, command.ShortName, command.DefaultLocale.GetValueOrDefault());
        if (organization.IsFailure)
        {
            return organization.Error;
        }

        // No save: the transaction decorator saves after a successful handler.
        db.Organizations.Add(organization.Value);
        return organization.Value.Id;
    }
}
