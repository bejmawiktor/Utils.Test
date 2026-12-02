using Microsoft.EntityFrameworkCore;

namespace Utils.Test.Persistence.Postgres;

/// <summary>
/// Hands a repository the context of the database one test owns. A service's context
/// decides for itself how it is configured, so this only knows how to build one from a
/// connection string.
/// </summary>
/// <typeparam name="TContext">The service's context.</typeparam>
public class TestDbContextFactory<TContext> : IDbContextFactory<TContext>
    where TContext : DbContext
{
    private Func<string, TContext> CreateContextFunc { get; }
    private string ConnectionString { get; }

    /// <summary>
    /// Initializes a factory building contexts against <paramref name="connectionString"/>.
    /// </summary>
    /// <param name="createContextFunc">Builds the context from a connection string.</param>
    /// <param name="connectionString">The database the contexts connect to.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="createContextFunc"/> or <paramref name="connectionString"/> is
    /// <see langword="null"/>.
    /// </exception>
    public TestDbContextFactory(Func<string, TContext> createContextFunc, string connectionString)
    {
        ArgumentNullException.ThrowIfNull(createContextFunc);
        ArgumentNullException.ThrowIfNull(connectionString);

        this.CreateContextFunc = createContextFunc;
        this.ConnectionString = connectionString;
    }

    /// <inheritdoc/>
    public TContext CreateDbContext() => this.CreateContextFunc(this.ConnectionString);
}
