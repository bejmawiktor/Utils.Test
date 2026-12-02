using TUnit.Core;
using Utils.Test.TestData;
using Utils.Validation;

namespace Utils.Test.Tests.Unit.TestData;

internal class ValueValidationErrorPairEnumerableExtensionTest
{
    private static ValueValidationErrorPair<string>[] NameTestData { get; } =
    [
        new("", new ValidationError("Name", "Name can't be empty.")),
        new("  ", new ValidationError("Name", "Name can't be whitespace.")),
    ];

    [Test]
    public async Task TestToTestDataRows_WhenPairsGiven_ThenRowPerPairIsReturnedInOrder()
    {
        IEnumerable<Func<TestDataRow<(string, string[])>>> rowFactories =
            ValueValidationErrorPairEnumerableExtensionTest.NameTestData.ToTestDataRows(
                "Name",
                value => $"request:{value}"
            );

        (string Request, string[] ExpectedErrors)[] cases =
        [
            .. rowFactories.Select(rowFactory => rowFactory().Data),
        ];

        using (Assert.Multiple())
        {
            _ = await Assert.That(cases).HasCount(2);
            _ = await Assert.That(cases[0].Request).IsEqualTo("request:");
            _ = await Assert
                .That(cases[0].ExpectedErrors)
                .IsEquivalentTo(
                    ExpectedErrors.Of(
                        ValueValidationErrorPairEnumerableExtensionTest.NameTestData[0].Error
                    )
                );
            _ = await Assert.That(cases[1].Request).IsEqualTo("request:  ");
            _ = await Assert
                .That(cases[1].ExpectedErrors)
                .IsEquivalentTo(
                    ExpectedErrors.Of(
                        ValueValidationErrorPairEnumerableExtensionTest.NameTestData[1].Error
                    )
                );
        }
    }

    [Test]
    public async Task TestToTestDataRows_WhenPairGiven_ThenRowIsNamedAfterFieldAndValue()
    {
        ValueValidationErrorPair<string>[] testData =
        [
            new("abc", new ValidationError("Currency", "Currency must be 3 characters long.")),
        ];

        Func<TestDataRow<(string, string[])>> rowFactory = testData
            .ToTestDataRows("Currency", value => value)
            .Single();

        _ = await Assert.That(rowFactory().DisplayName).IsEqualTo("Currency \"abc\"");
    }

    [Test]
    public async Task TestToTestDataRows_WhenPairsGiven_ThenBuilderRunsPerRowCreation()
    {
        int builderCalls = 0;

        IEnumerable<Func<TestDataRow<(string, string[])>>> rowFactories =
            ValueValidationErrorPairEnumerableExtensionTest.NameTestData.ToTestDataRows(
                "Name",
                value =>
                {
                    builderCalls++;

                    return value;
                }
            );

        _ = rowFactories.ToArray();

        _ = await Assert.That(builderCalls).IsEqualTo(2);
    }

    [Test]
    public async Task TestToTestDataRows_WhenNullFieldNameGiven_ThenArgumentNullExceptionIsThrown()
    {
        ArgumentNullException? exception = Assert.Throws<ArgumentNullException>(() =>
            ValueValidationErrorPairEnumerableExtensionTest.NameTestData.ToTestDataRows(
                null!,
                value => value
            )
        );

        _ = await Assert.That(exception!.ParamName).IsEqualTo("fieldName");
    }

    [Test]
    public async Task TestToTestDataRows_WhenNullBuilderGiven_ThenArgumentNullExceptionIsThrown()
    {
        ArgumentNullException? exception = Assert.Throws<ArgumentNullException>(() =>
            ValueValidationErrorPairEnumerableExtensionTest.NameTestData.ToTestDataRows<
                string,
                string
            >("Name", null!)
        );

        _ = await Assert.That(exception!.ParamName).IsEqualTo("builder");
    }

    [Test]
    public async Task TestToTestDataRows_WhenNullTestDataGiven_ThenArgumentNullExceptionIsThrown()
    {
        IEnumerable<ValueValidationErrorPair<string>> testData = null!;

        ArgumentNullException? exception = Assert.Throws<ArgumentNullException>(() =>
            testData.ToTestDataRows("Name", value => value)
        );

        _ = await Assert.That(exception!.ParamName).IsEqualTo("testData");
    }
}
