using Npgsql;
using Testcontainers.PostgreSql;

namespace Eqlio.Tests.Accounts;

/// <summary>One PostgreSQL container for the test run; every test gets its own database in it.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    // Each test's database keeps its own pool of connections until the run ends, so allow more than the default 100.
    private readonly PostgreSqlContainer container = new PostgreSqlBuilder("postgres:17-alpine")
        .WithCommand("-c", "max_connections=500")
        .Build();

    public Task InitializeAsync() => container.StartAsync();

    public Task DisposeAsync() => container.DisposeAsync().AsTask();

    public string NewDatabase() =>
        new NpgsqlConnectionStringBuilder(container.GetConnectionString())
        {
            Database = $"eqlio_{Guid.NewGuid():N}",
        }.ConnectionString;
}

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "PostgreSQL";
}
