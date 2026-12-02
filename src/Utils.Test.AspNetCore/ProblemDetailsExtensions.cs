using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace Utils.Test.AspNetCore;

/// <summary>
/// Reads the extension members an error carried into the response. Error metadata
/// becomes an RFC 7807 extension member, and over the wire it arrives as a
/// <see cref="JsonElement"/> rather than the type it was.
/// </summary>
public static class ProblemDetailsExtensions
{
    private static JsonSerializerOptions SerializerOptions { get; } =
        new(JsonSerializerDefaults.Web);

    extension(ProblemDetails? problemDetails)
    {
        /// <summary>
        /// Gets the extension member <paramref name="name"/>, as
        /// <typeparamref name="TValue"/>.
        /// </summary>
        /// <typeparam name="TValue">The type the member is read as.</typeparam>
        /// <param name="name">The member's name.</param>
        /// <returns>The member's value.</returns>
        /// <exception cref="InvalidOperationException">The member is absent.</exception>
        public TValue GetExtension<TValue>(string name)
        {
            object? value = null;

            _ = problemDetails?.Extensions.TryGetValue(name, out value);

            if (value is null)
            {
                throw new InvalidOperationException(
                    $"Problem details extension \"{name}\" is missing."
                );
            }

            return JsonSerializer.Deserialize<TValue>(
                JsonSerializer.Serialize(value, ProblemDetailsExtensions.SerializerOptions),
                ProblemDetailsExtensions.SerializerOptions
            )!;
        }

        /// <summary>
        /// Checks whether the extension member <paramref name="name"/> is present.
        /// </summary>
        /// <param name="name">The member's name.</param>
        /// <returns><see langword="true"/> when it is present.</returns>
        public bool HasExtension(string name) =>
            problemDetails?.Extensions.ContainsKey(name) ?? false;
    }
}
