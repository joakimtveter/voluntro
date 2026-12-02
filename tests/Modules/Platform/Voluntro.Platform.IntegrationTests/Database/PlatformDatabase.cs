using Voluntro.Testing.Database;

namespace Voluntro.Platform.IntegrationTests.Database;

/// <summary>
/// This project's Postgres, with the API connected to it. Plain <see cref="VoluntroApiFactory"/>: Platform is in
/// <c>ModuleList.All</c>, so the API registers it (and migrates its schema) as production does.
/// </summary>
public sealed class PlatformDatabase : PostgresDatabase<VoluntroApiFactory>;
