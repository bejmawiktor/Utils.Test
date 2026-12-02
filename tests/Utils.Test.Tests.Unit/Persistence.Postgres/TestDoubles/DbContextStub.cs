using Microsoft.EntityFrameworkCore;

namespace Utils.Test.Tests.Unit.Persistence.Postgres.TestDoubles;

public class DbContextStub(string connectionString) : DbContext
{
    public string ConnectionString { get; } = connectionString;
}
