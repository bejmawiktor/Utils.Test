using Utils.Functional;

namespace Utils.Test.TestData;

/// <summary>
/// Renders the errors a case expects into the form a test compares against, which is
/// what an <see cref="IError"/> turns into once a result is read.
/// </summary>
public static class ExpectedErrors
{
    /// <summary>
    /// Renders every error, in the order given.
    /// </summary>
    /// <param name="errors">The errors the case expects.</param>
    /// <returns>Their string representations, in the same order.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="errors"/> is <see langword="null"/>.</exception>
    public static string[] Of(params IError[] errors)
    {
        ArgumentNullException.ThrowIfNull(errors);

        return [.. errors.Select(error => error.ToString()!)];
    }
}
