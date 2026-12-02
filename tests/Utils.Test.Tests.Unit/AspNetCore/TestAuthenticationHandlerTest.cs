using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Utils.Test.AspNetCore;

namespace Utils.Test.Tests.Unit.AspNetCore;

internal class TestAuthenticationHandlerTest
{
    private const string SchemeName = "Test";

    [Test]
    public async Task TestHandleAuthenticateAsync_WhenUserIdGivenAsToken_ThenItBecomesTheSubject()
    {
        Guid userId = Guid.NewGuid();
        AuthenticateResult result = await TestAuthenticationHandlerTest.AuthenticateAsync(
            $"Bearer {userId}"
        );

        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Succeeded).IsTrue();
            _ = await Assert
                .That(
                    result.Principal?.FindFirst(TestAuthenticationHandler.SubjectClaimType)?.Value
                )
                .IsEqualTo(userId.ToString());
        }
    }

    [Test]
    public async Task TestHandleAuthenticateAsync_WhenSchemePrefixCasedDifferently_ThenTokenIsStillRead()
    {
        Guid userId = Guid.NewGuid();

        AuthenticateResult result = await TestAuthenticationHandlerTest.AuthenticateAsync(
            $"bearer {userId}"
        );

        _ = await Assert.That(result.Succeeded).IsTrue();
    }

    [Test]
    public async Task TestHandleAuthenticateAsync_WhenTokenIsNotAnIdentifier_ThenAuthenticationFails()
    {
        AuthenticateResult result = await TestAuthenticationHandlerTest.AuthenticateAsync(
            "Bearer not-an-identifier"
        );

        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Succeeded).IsFalse();
            _ = await Assert.That(result.Failure?.Message).IsEqualTo("Invalid access token.");
        }
    }

    [Test]
    public async Task TestHandleAuthenticateAsync_WhenNoHeaderGiven_ThenAuthenticationFails()
    {
        AuthenticateResult result = await TestAuthenticationHandlerTest.AuthenticateAsync(null);

        _ = await Assert.That(result.Succeeded).IsFalse();
    }

    [Test]
    public async Task TestHandleAuthenticateAsync_WhenSchemeMissingInHeader_ThenAuthenticationFails()
    {
        AuthenticateResult result = await TestAuthenticationHandlerTest.AuthenticateAsync(
            Guid.NewGuid().ToString()
        );

        _ = await Assert.That(result.Succeeded).IsFalse();
    }

    private static async Task<AuthenticateResult> AuthenticateAsync(string? authorizationHeader)
    {
        Mock<IOptionsMonitor<AuthenticationSchemeOptions>> optionsMonitorMock = new();
        _ = optionsMonitorMock
            .Setup(monitor => monitor.Get(It.IsAny<string>()))
            .Returns(new AuthenticationSchemeOptions());

        TestAuthenticationHandler handler = new(
            optionsMonitorMock.Object,
            NullLoggerFactory.Instance,
            UrlEncoder.Default
        );
        DefaultHttpContext httpContext = new();

        if (authorizationHeader is not null)
        {
            httpContext.Request.Headers.Authorization = authorizationHeader;
        }

        await handler.InitializeAsync(
            new AuthenticationScheme(
                TestAuthenticationHandlerTest.SchemeName,
                TestAuthenticationHandlerTest.SchemeName,
                typeof(TestAuthenticationHandler)
            ),
            httpContext
        );

        return await handler.AuthenticateAsync();
    }
}
