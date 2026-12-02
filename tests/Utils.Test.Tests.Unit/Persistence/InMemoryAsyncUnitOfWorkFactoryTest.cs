using Utils.Test.Persistence;
using Utils.Test.Tests.Unit.Persistence.TestDoubles;

namespace Utils.Test.Tests.Unit.Persistence;

internal class InMemoryAsyncUnitOfWorkFactoryTest
{
    [Test]
    public async Task TestCreateAsync_WhenUnitOfWorkGiven_ThenTheSameOneIsReturnedEveryTime()
    {
        UnitOfWorkStub unitOfWork = new();
        InMemoryAsyncUnitOfWorkFactory<UnitOfWorkStub> factory = new(unitOfWork);

        using (Assert.Multiple())
        {
            _ = await Assert.That(await factory.CreateAsync()).IsSameReferenceAs(unitOfWork);
            _ = await Assert.That(await factory.CreateAsync()).IsSameReferenceAs(unitOfWork);
        }
    }

    [Test]
    public async Task TestCreateAsync_WhenFuncGiven_ThenUnitOfWorkPerCallIsReturned()
    {
        InMemoryAsyncUnitOfWorkFactory<UnitOfWorkStub> factory = new(() => new UnitOfWorkStub());

        UnitOfWorkStub firstUnitOfWork = await factory.CreateAsync();
        UnitOfWorkStub secondUnitOfWork = await factory.CreateAsync();

        _ = await Assert.That(firstUnitOfWork).IsNotSameReferenceAs(secondUnitOfWork);
    }

    [Test]
    public async Task TestConstructor_WhenNullFuncGiven_ThenArgumentNullExceptionIsThrown()
    {
        ArgumentNullException? exception = Assert.Throws<ArgumentNullException>(() =>
            new InMemoryAsyncUnitOfWorkFactory<UnitOfWorkStub>((Func<UnitOfWorkStub>)null!)
        );

        _ = await Assert.That(exception!.ParamName).IsEqualTo("createUnitOfWorkFunc");
    }

    [Test]
    public async Task TestConstructor_WhenNullUnitOfWorkGiven_ThenArgumentNullExceptionIsThrown()
    {
        ArgumentNullException? exception = Assert.Throws<ArgumentNullException>(() =>
            new InMemoryAsyncUnitOfWorkFactory<UnitOfWorkStub>((UnitOfWorkStub)null!)
        );

        _ = await Assert.That(exception!.ParamName).IsEqualTo("unitOfWork");
    }
}
