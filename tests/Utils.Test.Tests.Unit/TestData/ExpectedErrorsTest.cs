using Utils.Functional;
using Utils.Test.TestData;
using Utils.Validation;

namespace Utils.Test.Tests.Unit.TestData;

internal class ExpectedErrorsTest
{
    [Test]
    public async Task TestOf_WhenErrorsGiven_ThenTheirRenderingsAreReturnedInOrder()
    {
        ValidationError nameError = new("Name", "Name can't be empty.");
        ValidationError currencyError = new("Currency", "Currency must be 3 characters long.");

        string[] expectedErrors = ExpectedErrors.Of(nameError, currencyError);

        _ = await Assert
            .That(expectedErrors)
            .IsEquivalentTo(new[] { nameError.ToString(), currencyError.ToString() });
    }

    [Test]
    public async Task TestOf_WhenNoErrorsGiven_ThenNoErrorIsReturned()
    {
        string[] expectedErrors = ExpectedErrors.Of();

        _ = await Assert.That(expectedErrors).IsEmpty();
    }

    [Test]
    public async Task TestOf_WhenErrorGiven_ThenItIsRenderedAsItReadsInAResult()
    {
        Error error = new("Order could not be created.");

        string[] expectedErrors = ExpectedErrors.Of(error);

        _ = await Assert.That(expectedErrors.Single()).IsEqualTo(error.ToString());
    }

    [Test]
    public async Task TestOf_WhenNullErrorsGiven_ThenArgumentNullExceptionIsThrown()
    {
        ArgumentNullException? exception = Assert.Throws<ArgumentNullException>(() =>
            ExpectedErrors.Of(null!)
        );

        _ = await Assert.That(exception!.ParamName).IsEqualTo("errors");
    }
}
