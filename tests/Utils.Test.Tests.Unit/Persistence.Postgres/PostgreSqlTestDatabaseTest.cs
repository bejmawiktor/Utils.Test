using Testcontainers.PostgreSql;
using Utils.Test.Persistence.Postgres;

namespace Utils.Test.Tests.Unit.Persistence.Postgres;

// Cloning a template and starting the container are covered by the services' own
// integration suites, which have a broker and a database to run against. What is unit
// testable here is the wiring around them.
internal class PostgreSqlTestDatabaseTest
{
    private const string Image = "postgres:15.1";

    [Test]
    public async Task TestCreateContainerBuilder_WhenCalled_ThenContainerIsBuilt()
    {
        PostgreSqlContainer container = PostgreSqlTestDatabase
            .CreateContainerBuilder(PostgreSqlTestDatabaseTest.Image, "test", "user", "password")
            .Build();

        _ = await Assert.That(container).IsNotNull();
    }

    [Test]
    public async Task TestCreateContainerBuilder_WhenNullImageGiven_ThenArgumentNullExceptionIsThrown()
    {
        ArgumentNullException? exception = Assert.Throws<ArgumentNullException>(() =>
            PostgreSqlTestDatabase.CreateContainerBuilder(null!)
        );

        _ = await Assert.That(exception!.ParamName).IsEqualTo("image");
    }

    [Test]
    public async Task TestConstructor_WhenNullContainerGiven_ThenArgumentNullExceptionIsThrown()
    {
        ArgumentNullException? exception = Assert.Throws<ArgumentNullException>(() =>
            new PostgreSqlTestDatabase(null!)
        );

        _ = await Assert.That(exception!.ParamName).IsEqualTo("container");
    }

    [Test]
    public async Task TestStartAsync_WhenNullCreateSchemaFuncGiven_ThenArgumentNullExceptionIsThrown()
    {
        PostgreSqlTestDatabase testDatabase = new(
            PostgreSqlTestDatabase.CreateContainerBuilder(PostgreSqlTestDatabaseTest.Image).Build()
        );

        ArgumentNullException? exception = await Assert.ThrowsAsync<ArgumentNullException>(
            async () =>
                await testDatabase.StartAsync(null!)
        );

        _ = await Assert.That(exception!.ParamName).IsEqualTo("createSchemaAsync");
    }

    [Test]
    public async Task TestClearPool_WhenNullConnectionStringGiven_ThenArgumentNullExceptionIsThrown()
    {
        ArgumentNullException? exception = Assert.Throws<ArgumentNullException>(() =>
            PostgreSqlTestDatabase.ClearPool(null!)
        );

        _ = await Assert.That(exception!.ParamName).IsEqualTo("connectionString");
    }
}
