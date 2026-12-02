using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Voluntro.Platform.Domain;
using Voluntro.Platform.Domain.Organizations;
using Voluntro.Platform.Infrastructure.Persistence;
using Voluntro.Platform.IntegrationTests.Database;

namespace Voluntro.Platform.IntegrationTests;

/// <summary>
/// The Organization's mapping against a real Postgres, migrated as the MigrationService does it: its value objects in
/// the agreed columns, enabled locales as text, and the singleton that keeps out a second row.
/// </summary>
public sealed class OrganizationPersistenceTests(PlatformDatabase database) : DatabaseTests(database)
{
    [Fact]
    public async Task A_created_Organization_is_read_back()
    {
        var ct = TestContext.Current.CancellationToken;
        var created = Organization.Create("Menigheten", "Men.", Locale.En).Value;
        await SaveAsync<PlatformDbContext>(created);

        await using var scope = CreateScope();
        var read = await Db(scope).Organizations.SingleAsync(ct);

        Assert.Equal(created.Id, read.Id);
        Assert.Equal("Menigheten", read.Name);
        Assert.Equal("Men.", read.ShortName);
        Assert.Equal(created.Localization, read.Localization);
        Assert.Equal(ContactDetails.None, read.ContactDetails);
        Assert.Null(read.OrganizationNumber);
        Assert.Null(read.Website);
        Assert.Null(read.Address);
        Assert.Equal("NO", read.Country);
        Assert.Equal("NOK", read.Currency);
        Assert.NotEqual(0u, read.Version);
    }

    // EF builds the list itself when it loads the Organization, so this isn't covered by the domain's own test.
    [Fact]
    public async Task The_enabled_locales_of_a_loaded_Organization_cant_be_changed_through_the_list()
    {
        var ct = TestContext.Current.CancellationToken;
        await SaveAsync<PlatformDbContext>(Organization.Create("Menigheten", null, Locale.Nb).Value);

        await using var scope = CreateScope();
        var read = await Db(scope).Organizations.SingleAsync(ct);

        var list = Assert.IsAssignableFrom<IList<Locale>>(read.Localization.EnabledLocales);
        Assert.Throws<NotSupportedException>(() => list[0] = Locale.En);
    }

    // Written with SQL, because nothing in the domain sets these yet (#28): this proves which column each value object
    // reads, and that EF loads them through their private constructors.
    [Fact]
    public async Task Value_objects_are_read_from_their_agreed_columns()
    {
        var ct = TestContext.Current.CancellationToken;
        await SaveAsync<PlatformDbContext>(Organization.Create("Menigheten", null, Locale.Nb).Value);

        await using (var write = CreateScope())
        {
            await Db(write).Database.ExecuteSqlAsync(
                $"""
                UPDATE platform.organization SET
                    organization_number = '923609016',
                    contact_email = 'post@example.no',
                    contact_phone = '+47 22 00 00 00',
                    website = 'https://example.no',
                    address_care_of = 'c/o Kari',
                    address_street = 'Kirkegata 1',
                    address_postal_code = '0150',
                    address_city = 'Oslo'
                """,
                ct);
        }

        await using var scope = CreateScope();
        var read = await Db(scope).Organizations.SingleAsync(ct);

        Assert.Equal(OrganizationNumber.Create("923609016").Value, read.OrganizationNumber);
        Assert.Equal(new ContactDetails(Email.Create("post@example.no").Value, Phone.Create("+47 22 00 00 00").Value), read.ContactDetails);
        Assert.Equal(Website.Create("https://example.no").Value, read.Website);
        Assert.Equal(Address.Create("c/o Kari", "Kirkegata 1", "0150", "Oslo").Value, read.Address);
    }

    [Fact]
    public async Task Locales_are_stored_as_text_by_member_name()
    {
        var ct = TestContext.Current.CancellationToken;
        await SaveAsync<PlatformDbContext>(Organization.Create("Menigheten", null, Locale.En).Value);

        await using var scope = CreateScope();
        var stored = await Db(scope).Database
            .SqlQuery<string>($"""SELECT localization_default_locale || ' ' || localization_enabled_locales::text AS "Value" FROM platform.organization""")
            .SingleAsync(ct);

        Assert.Equal("En {Nb,En}", stored);
    }

    [Fact]
    public async Task A_second_Organization_breaks_the_singleton_index()
    {
        var ct = TestContext.Current.CancellationToken;
        await SaveAsync<PlatformDbContext>(Organization.Create("Menigheten", null, Locale.Nb).Value);

        await using var scope = CreateScope();
        var db = Db(scope);
        db.Organizations.Add(Organization.Create("Den andre", null, Locale.Nb).Value);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(ct));
        var postgres = Assert.IsType<PostgresException>(exception.InnerException);
        Assert.Equal(PostgresErrorCodes.UniqueViolation, postgres.SqlState);
        Assert.Equal("ix_organization_singleton", postgres.ConstraintName);
    }

    [Fact]
    public async Task A_row_with_another_singleton_value_breaks_the_check_constraint()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var scope = CreateScope();

        var exception = await Assert.ThrowsAsync<PostgresException>(() => Db(scope).Database.ExecuteSqlAsync(
            $"""
            INSERT INTO platform.organization (id, name, country, currency, singleton,
                localization_default_locale, localization_enabled_locales, localization_time_zone,
                created_at, created_by, modified_at, modified_by)
            VALUES (gen_random_uuid(), 'Rå', 'NO', 'NOK', 2, 'Nb', ARRAY['Nb'], 'Europe/Oslo',
                now(), gen_random_uuid(), now(), gen_random_uuid())
            """,
            ct));

        Assert.Equal(PostgresErrorCodes.CheckViolation, exception.SqlState);
        Assert.Equal("ck_organization_singleton", exception.ConstraintName);
    }

    private static PlatformDbContext Db(AsyncServiceScope scope) => scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
}
