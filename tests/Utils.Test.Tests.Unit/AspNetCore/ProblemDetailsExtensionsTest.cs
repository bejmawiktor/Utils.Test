using Microsoft.AspNetCore.Mvc;
using Utils.Test.AspNetCore;

namespace Utils.Test.Tests.Unit.AspNetCore;

internal class ProblemDetailsExtensionsTest
{
    [Test]
    public async Task TestGetExtension_WhenMemberPresent_ThenItIsReturned()
    {
        ProblemDetails problemDetails = new()
        {
            Extensions = { ["errorCode"] = "ORD-001", ["retryable"] = true },
        };

        using (Assert.Multiple())
        {
            _ = await Assert
                .That(problemDetails.GetExtension<string>("errorCode"))
                .IsEqualTo("ORD-001");
            _ = await Assert.That(problemDetails.GetExtension<bool>("retryable")).IsTrue();
        }
    }

    [Test]
    public async Task TestGetExtension_WhenMemberAbsent_ThenInvalidOperationExceptionIsThrown()
    {
        ProblemDetails problemDetails = new();

        InvalidOperationException? exception = Assert.Throws<InvalidOperationException>(() =>
            problemDetails.GetExtension<string>("errorCode")
        );

        _ = await Assert
            .That(exception!.Message)
            .IsEqualTo("Problem details extension \"errorCode\" is missing.");
    }

    [Test]
    public async Task TestGetExtension_WhenProblemDetailsNull_ThenInvalidOperationExceptionIsThrown()
    {
        ProblemDetails? problemDetails = null;

        _ = await Assert
            .That(
                Assert.Throws<InvalidOperationException>(() =>
                    problemDetails.GetExtension<string>("errorCode")
                )
            )
            .IsNotNull();
    }

    [Test]
    public async Task TestHasExtension_WhenMemberPresent_ThenTrueIsReturned()
    {
        ProblemDetails problemDetails = new() { Extensions = { ["traceId"] = "00-2f7c" } };

        using (Assert.Multiple())
        {
            _ = await Assert.That(problemDetails.HasExtension("traceId")).IsTrue();
            _ = await Assert.That(problemDetails.HasExtension("errorCode")).IsFalse();
        }
    }

    [Test]
    public async Task TestHasExtension_WhenProblemDetailsNull_ThenFalseIsReturned()
    {
        ProblemDetails? problemDetails = null;

        _ = await Assert.That(problemDetails.HasExtension("traceId")).IsFalse();
    }
}
