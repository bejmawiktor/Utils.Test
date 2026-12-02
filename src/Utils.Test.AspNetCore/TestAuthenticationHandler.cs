using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Utils.Test.AspNetCore;

/// <summary>
/// Stands in for the identity provider in an acceptance suite: it treats the bearer
/// token as the acting user's id and puts it in the <c>sub</c> claim, which is where
/// every endpoint reads the acting user from. A token that is not an identifier still
/// yields <c>401</c>, so the unauthorized paths stay covered.
/// </summary>
public class TestAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder
) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    private const string BearerPrefix = "Bearer ";

    /// <summary>
    /// The claim the acting user's id is put in.
    /// </summary>
    public const string SubjectClaimType = "sub";

    /// <inheritdoc/>
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? header = this.Request.Headers.Authorization.FirstOrDefault();

        if (
            header is null
            || !header.StartsWith(
                TestAuthenticationHandler.BearerPrefix,
                StringComparison.OrdinalIgnoreCase
            )
            || !Guid.TryParse(
                header[TestAuthenticationHandler.BearerPrefix.Length..].Trim(),
                out Guid userId
            )
        )
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid access token."));
        }

        ClaimsIdentity identity = new(
            [new Claim(TestAuthenticationHandler.SubjectClaimType, userId.ToString())],
            this.Scheme.Name
        );

        return Task.FromResult(
            AuthenticateResult.Success(
                new AuthenticationTicket(new ClaimsPrincipal(identity), this.Scheme.Name)
            )
        );
    }
}
