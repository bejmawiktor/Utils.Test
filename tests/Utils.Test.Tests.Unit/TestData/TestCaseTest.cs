using TUnit.Core;
using Utils.Test.TestData;

namespace Utils.Test.Tests.Unit.TestData;

internal class TestCaseTest
{
    [Test]
    public async Task TestOf_WhenDataAndTestNameGiven_ThenRowCarriesBoth()
    {
        Func<TestDataRow<int>> rowFactory = TestCase.Of(42, "the answer");

        TestDataRow<int> row = rowFactory();

        using (Assert.Multiple())
        {
            _ = await Assert.That(row.Data).IsEqualTo(42);
            _ = await Assert.That(row.DisplayName).IsEqualTo("the answer");
        }
    }

    [Test]
    public async Task TestOf_WhenNullDataGiven_ThenRowCarriesNull()
    {
        Func<TestDataRow<string?>> rowFactory = TestCase.Of<string?>(null, "no value");

        TestDataRow<string?> row = rowFactory();

        _ = await Assert.That(row.Data).IsNull();
    }

    [Test]
    public async Task TestOf_WhenFactoryInvokedTwice_ThenRowIsCreatedPerInvocation()
    {
        Func<TestDataRow<int>> rowFactory = TestCase.Of(1, "one");

        TestDataRow<int> firstRow = rowFactory();
        TestDataRow<int> secondRow = rowFactory();

        _ = await Assert.That(firstRow).IsNotSameReferenceAs(secondRow);
    }

    [Test]
    public async Task TestOf_WhenNullTestNameGiven_ThenArgumentNullExceptionIsThrown()
    {
        ArgumentNullException? exception = Assert.Throws<ArgumentNullException>(() =>
            TestCase.Of(42, null!)
        );

        _ = await Assert.That(exception!.ParamName).IsEqualTo("testName");
    }
}
