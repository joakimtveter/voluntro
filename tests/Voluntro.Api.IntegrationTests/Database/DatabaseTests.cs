using Voluntro.Testing.Database;

namespace Voluntro.Api.IntegrationTests.Database;

/// <summary>
/// Base class for this project's database tests: puts them in the <see cref="DatabaseCollection"/> (xUnit inherits the
/// attribute); <see cref="DatabaseTests{TApi}"/> empties the tables before each one.
/// </summary>
[Collection<DatabaseCollection>]
public abstract class DatabaseTests(SampleDatabase database) : DatabaseTests<SampleApiFactory>(database);
