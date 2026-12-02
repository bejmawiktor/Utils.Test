using TUnit.Core;
using Utils.Validation;

namespace Utils.Test.TestData;

/// <summary>
/// An invalid value together with the error it has to produce, so a set of values can
/// be declared once and reused by every case shape that carries that value.
/// </summary>
/// <typeparam name="TValue">The type of the invalid value.</typeparam>
/// <param name="Value">The invalid value.</param>
/// <param name="Error">The error the value has to produce.</param>
public record ValueValidationErrorPair<TValue>(TValue Value, ValidationError Error);

/// <summary>
/// Turns a set of <see cref="ValueValidationErrorPair{TValue}"/> into the rows a data
/// source yields.
/// </summary>
public static class ValueValidationErrorPairEnumerableExtension
{
    extension<TValue>(IEnumerable<ValueValidationErrorPair<TValue>> testData)
    {
        /// <summary>
        /// Projects every pair into a row carrying what <paramref name="builder"/> made of
        /// the value and the errors it has to produce, named after
        /// <paramref name="fieldName"/> and the value itself.
        /// </summary>
        /// <typeparam name="TBuilderResult">What the builder makes of one value.</typeparam>
        /// <param name="fieldName">The field the value sits on, which names the case.</param>
        /// <param name="builder">Builds the case's input from one invalid value.</param>
        /// <returns>One row per pair, in the order given.</returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="testData"/>, <paramref name="fieldName"/> or
        /// <paramref name="builder"/> is <see langword="null"/>.
        /// </exception>
        public IEnumerable<
            Func<TestDataRow<(TBuilderResult, string[])>>
        > ToTestDataRows<TBuilderResult>(string fieldName, Func<TValue, TBuilderResult> builder)
        {
            ArgumentNullException.ThrowIfNull(testData);
            ArgumentNullException.ThrowIfNull(fieldName);
            ArgumentNullException.ThrowIfNull(builder);

            return testData.Select(data =>
                TestCase.Of<(TBuilderResult, string[])>(
                    (builder(data.Value), ExpectedErrors.Of(data.Error)),
                    $"{fieldName} \"{data.Value}\""
                )
            );
        }
    }
}
