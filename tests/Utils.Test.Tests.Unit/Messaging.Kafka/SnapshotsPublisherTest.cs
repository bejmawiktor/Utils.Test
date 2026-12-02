using Microsoft.Extensions.Hosting;
using Moq;
using Utils.Test.Messaging.Kafka;

namespace Utils.Test.Tests.Unit.Messaging.Kafka;

internal class SnapshotsPublisherTest
{
    private record SnapshotStub(Guid Id);

    [Test]
    public async Task TestConstructor_WhenNullHostGiven_ThenArgumentNullExceptionIsThrown()
    {
        ArgumentNullException? exception = Assert.Throws<ArgumentNullException>(() =>
            new SnapshotsPublisher<SnapshotStub>(null!, snapshot => snapshot.Id.ToString())
        );

        _ = await Assert.That(exception!.ParamName).IsEqualTo("host");
    }

    [Test]
    public async Task TestConstructor_WhenNullKeySelectorGiven_ThenArgumentNullExceptionIsThrown()
    {
        ArgumentNullException? exception = Assert.Throws<ArgumentNullException>(() =>
            new SnapshotsPublisher<SnapshotStub>(new Mock<IHost>().Object, null!)
        );

        _ = await Assert.That(exception!.ParamName).IsEqualTo("keySelector");
    }

    [Test]
    public async Task TestDispose_WhenCalled_ThenHostIsDisposed()
    {
        Mock<IHost> hostMock = new();
        SnapshotsPublisher<SnapshotStub> publisher = new(
            hostMock.Object,
            snapshot => snapshot.Id.ToString()
        );

        publisher.Dispose();

        hostMock.Verify(host => host.Dispose(), Times.Once);

        _ = await Assert.That(true).IsTrue();
    }
}
