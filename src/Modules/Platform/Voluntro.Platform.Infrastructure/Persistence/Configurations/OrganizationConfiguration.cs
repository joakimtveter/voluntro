using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Voluntro.Platform.Domain.Organizations;

namespace Voluntro.Platform.Infrastructure.Persistence.Configurations;

/// <summary>
/// Only what the conventions can't know. Value objects are complex types in the Organization's row (ADR-0015); their
/// columns are named by the snake_case convention (<c>address_postal_code</c>), except the single-value ones, which get
/// explicit names instead of EF's <c>…_value</c>. Column lengths repeat the domain's limits.
/// </summary>
public sealed class OrganizationConfiguration : IEntityTypeConfiguration<Organization>
{
    /// <summary>
    /// The shadow column that allows only one row: always 1 (its default), unique, and checked to be 1, so a raw insert
    /// with another value fails too. An int, not a bool defaulting to true: EF can't tell an unset false from a real one.
    /// </summary>
    internal const string SingletonColumn = "singleton";

    public void Configure(EntityTypeBuilder<Organization> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("organization", table =>
            table.HasCheckConstraint("ck_organization_singleton", $"{SingletonColumn} = 1"));

        builder.Property<int>(SingletonColumn).HasDefaultValue(1);
        builder.HasIndex(SingletonColumn).IsUnique();

        builder.Property(organization => organization.Name).HasMaxLength(Organization.NameMaxLength);
        builder.Property(organization => organization.ShortName).HasMaxLength(Organization.ShortNameMaxLength);

        builder.ComplexProperty(organization => organization.OrganizationNumber, number => number
            .Property(n => n.Value).HasColumnName("organization_number").HasMaxLength(OrganizationNumber.Length));

        builder.ComplexProperty(organization => organization.ContactDetails, contact =>
        {
            contact.ComplexProperty(c => c.Email, email => email
                .Property(e => e.Value).HasColumnName("contact_email").HasMaxLength(Email.MaxLength));
            contact.ComplexProperty(c => c.Phone, phone => phone
                .Property(p => p.Value).HasColumnName("contact_phone").HasMaxLength(Phone.MaxLength));
        });

        builder.ComplexProperty(organization => organization.Website, website => website
            .Property(w => w.Value).HasColumnName("website").HasMaxLength(Website.MaxLength));

        builder.ComplexProperty(organization => organization.Address, address =>
        {
            address.Property(a => a.CareOf).HasMaxLength(Address.CareOfMaxLength);
            address.Property(a => a.Street).HasMaxLength(Address.StreetMaxLength);
            address.Property(a => a.PostalCode).HasMaxLength(Address.PostalCodeLength);
            address.Property(a => a.City).HasMaxLength(Address.CityMaxLength);
        });

        // The enum-as-text convention doesn't reach a primitive collection's elements; without this the column is
        // integer[] (#37, which will make it a convention).
        builder.ComplexProperty(organization => organization.Localization, localization => localization
            .PrimitiveCollection(l => l.EnabledLocales).ElementType(locale => locale.HasConversion<string>()));
    }
}
