using Utils.Test.Persistence.Postgres;
using Utils.Test.Tests.Unit.Persistence.Postgres.TestDoubles;

namespace Utils.Test.Tests.Unit.Persistence.Postgres;

internal class TestDbContextFactoryTest
{
    private const string ConnectionString = "Host=localhost;Database=test;";

    [Test]
    public async Task TestCreateDbContext_WhenCalled_ThenContextIsBuiltForTheGivenDatabase()
    {
        TestDbContextFactory<DbContextStub> factory = new(
            connectionString => new DbContextStub(connectionString),
            TestDbContextFactoryTest.ConnectionString
        );

        using DbContextStub context = factory.CreateDbContext();

        _ = await Assert
            .That(context.ConnectionString)
            .IsEqualTo(TestDbContextFactoryTest.ConnectionString);
    }

    [Test]
    public async Task TestCreateDbContext_WhenCalledTwice_ThenContextPerCallIsReturned()
    {
        TestDbContextFactory<DbContextStub> factory = new(
            connectionString => new DbContextStub(connectionString),
            TestDbContextFactoryTest.ConnectionString
        );

        using DbContextStub firstContext = factory.CreateDbContext();
        using DbContextStub secondContext = factory.CreateDbContext();

        _ = await Assert.That(firstContext).IsNotSameReferenceAs(secondContext);
    }

    [Test]
    public async Task TestConstructor_WhenNullCreateContextFuncGiven_ThenArgumentNullExceptionIsThrown()
    {
        ArgumentNullException? exception = Assert.Throws<ArgumentNullException>(() =>
            new TestDbContextFactory<DbContextStub>(
                null!,
                TestDbContextFactoryTest.ConnectionString
            )
        );

        _ = await Assert.That(exception!.ParamName).IsEqualTo("createContextFunc");
    }

    [Test]
    public async Task TestConstructor_WhenNullConnectionStringGiven_ThenArgumentNullExceptionIsThrown()
    {
        ArgumentNullException? exception = Assert.Throws<ArgumentNullException>(() =>
            new TestDbContextFactory<DbContextStub>(
                connectionString => new DbContextStub(connectionString),
                null!
            )
        );

        _ = await Assert.That(exception!.ParamName).IsEqualTo("connectionString");
    }
}
