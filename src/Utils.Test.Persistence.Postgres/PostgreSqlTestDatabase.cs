using Npgsql;
using Testcontainers.PostgreSql;

namespace Utils.Test.Persistence.Postgres;

/// <summary>
/// One Postgres container for a test suite, with a template database created once and
/// a copy of it per test. Cloning a template costs a fraction of applying the schema
/// and dropping the database again, and a database per test is what lets the suite run
/// in parallel.
/// </summary>
public sealed class PostgreSqlTestDatabase
{
    private const string MaintenanceDatabaseName = "postgres";

    private PostgreSqlContainer Container { get; }
    private string TemplateDatabaseName { get; }
    private string DatabaseNamePrefix { get; }

    /// <summary>
    /// Initializes a test database over <paramref name="container"/>.
    /// </summary>
    /// <param name="container">The container, built with <see cref="CreateContainerBuilder"/>.</param>
    /// <param name="templateDatabaseName">The database every test's copy is made from.</param>
    /// <param name="databaseNamePrefix">Prefixes the name of every database handed to a test.</param>
    /// <exception cref="ArgumentNullException"><paramref name="container"/> is <see langword="null"/>.</exception>
    public PostgreSqlTestDatabase(
        PostgreSqlContainer container,
        string templateDatabaseName = "test_template",
        string databaseNamePrefix = "test"
    )
    {
        ArgumentNullException.ThrowIfNull(container);
        ArgumentNullException.ThrowIfNull(templateDatabaseName);
        ArgumentNullException.ThrowIfNull(databaseNamePrefix);

        this.Container = container;
        this.TemplateDatabaseName = templateDatabaseName;
        this.DatabaseNamePrefix = databaseNamePrefix;
    }

    /// <summary>
    /// Builds a container tuned for a test suite: the data directory in memory and
    /// durability off, because the container is thrown away with the suite, and room for
    /// a connection pool per test.
    /// </summary>
    /// <param name="image">The Postgres image to run.</param>
    /// <param name="database">The initial database name.</param>
    /// <param name="username">The user to create.</param>
    /// <param name="password">That user's password.</param>
    /// <param name="maxConnections">The server's connection limit.</param>
    /// <returns>The builder, for further configuration before <c>Build()</c>.</returns>
    public static PostgreSqlBuilder CreateContainerBuilder(
        string image,
        string? database = null,
        string? username = null,
        string? password = null,
        int maxConnections = 500
    )
    {
        ArgumentNullException.ThrowIfNull(image);

        PostgreSqlBuilder builder = new PostgreSqlBuilder(image)
            .WithTmpfsMount("/var/lib/postgresql/data")
            .WithCommand(
                "-c",
                "fsync=off",
                "-c",
                "full_page_writes=off",
                "-c",
                "synchronous_commit=off",
                "-c",
                $"max_connections={maxConnections}"
            );

        if (database is not null)
        {
            builder = builder.WithDatabase(database);
        }

        if (username is not null)
        {
            builder = builder.WithUsername(username);
        }

        if (password is not null)
        {
            builder = builder.WithPassword(password);
        }

        return builder;
    }

    /// <summary>
    /// Starts the container and builds the template with
    /// <paramref name="createSchemaAsync"/>, which receives the template's connection
    /// string and applies the schema to it — through migrations or
    /// <c>EnsureCreatedAsync</c>, whichever the service's suite uses.
    /// </summary>
    /// <param name="createSchemaAsync">Applies the schema to the template database.</param>
    /// <returns>A task that completes once the template is ready to be copied.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="createSchemaAsync"/> is <see langword="null"/>.</exception>
    public async Task StartAsync(Func<string, Task> createSchemaAsync)
    {
        ArgumentNullException.ThrowIfNull(createSchemaAsync);

        await this.Container.StartAsync();

        await createSchemaAsync(this.CreateConnectionString(this.TemplateDatabaseName));

        // Postgres refuses to copy a template another session is still connected to, and
        // a pooled connection outlives the context that opened it.
        NpgsqlConnection.ClearAllPools();
    }

    /// <summary>
    /// Copies the template into a database of its own and hands back its connection
    /// string. A test calls this once, before it touches the schema.
    /// </summary>
    /// <returns>The connection string of the fresh database.</returns>
    public async Task<string> CloneTemplateAsync()
    {
        string databaseName = $"{this.DatabaseNamePrefix}_{Guid.NewGuid():N}";

        await using NpgsqlConnection connection = new(
            this.CreateConnectionString(PostgreSqlTestDatabase.MaintenanceDatabaseName)
        );

        await connection.OpenAsync();

        await using NpgsqlCommand command = new(
            $"CREATE DATABASE \"{databaseName}\" TEMPLATE \"{this.TemplateDatabaseName}\";",
            connection
        );

        _ = await command.ExecuteNonQueryAsync();

        return this.CreateConnectionString(databaseName);
    }

    /// <summary>
    /// Gets the connection string of a database on this server.
    /// </summary>
    /// <param name="databaseName">The database to connect to.</param>
    /// <returns>Its connection string.</returns>
    public string CreateConnectionString(string databaseName)
    {
        ArgumentNullException.ThrowIfNull(databaseName);

        return new NpgsqlConnectionStringBuilder(this.Container.GetConnectionString())
        {
            Database = databaseName,
        }.ToString();
    }

    /// <summary>
    /// Closes the pooled connections of one test's database. A test calls it when it is
    /// done, so a long suite does not keep a pool per database it ever opened.
    /// </summary>
    /// <param name="connectionString">The connection string whose pool to clear.</param>
    public static void ClearPool(string connectionString)
    {
        ArgumentNullException.ThrowIfNull(connectionString);

        NpgsqlConnection.ClearPool(new NpgsqlConnection(connectionString));
    }

    /// <summary>
    /// Stops and removes the container. Every database it held goes with it, so nothing
    /// drops a database during the run.
    /// </summary>
    /// <returns>A task that completes once the container is gone.</returns>
    public async Task StopAsync()
    {
        await this.Container.StopAsync();
        await this.Container.DisposeAsync();
    }
}
