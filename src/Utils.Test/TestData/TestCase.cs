using TUnit.Core;

namespace Utils.Test.TestData;

/// <summary>
/// Creates the rows a TUnit data source hands to a test, pairing each case's data
/// with the name the runner shows for it.
/// </summary>
public static class TestCase
{
    /// <summary>
    /// Creates a factory of a <see cref="TestDataRow{TData}"/> carrying
    /// <paramref name="data"/> under <paramref name="testName"/>.
    /// </summary>
    /// <typeparam name="TData">The shape of one case's data.</typeparam>
    /// <param name="data">The data the test receives.</param>
    /// <param name="testName">The human description the runner shows for the case.</param>
    /// <returns>A factory creating the row, which a data source yields.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="testName"/> is <see langword="null"/>.</exception>
    public static Func<TestDataRow<TData>> Of<TData>(TData data, string testName)
    {
        ArgumentNullException.ThrowIfNull(testName);

        return () => new TestDataRow<TData>(data, testName);
    }
}
