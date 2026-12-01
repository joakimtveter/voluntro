using Voluntro.Testing.Database;

namespace Voluntro.Api.IntegrationTests.Database;

/// <summary>This project's Postgres, with the <see cref="SampleApiFactory"/> connected to it.</summary>
public sealed class SampleDatabase : PostgresDatabase<SampleApiFactory>;
