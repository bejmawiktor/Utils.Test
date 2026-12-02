using Utils.Test.Messaging.Kafka;

namespace Utils.Test.Tests.Unit.Messaging.Kafka;

internal class SnapshotsContainerBuilderTest
{
    private record SnapshotStub(Guid Id);

    [Test]
    public async Task TestForTopic_WhenNullBootstrapServersGiven_ThenArgumentNullExceptionIsThrown()
    {
        ArgumentNullException? exception = Assert.Throws<ArgumentNullException>(() =>
            SnapshotsContainerBuilder<SnapshotStub>.ForTopic(null!, "topic")
        );

        _ = await Assert.That(exception!.ParamName).IsEqualTo("bootstrapServers");
    }

    [Test]
    public async Task TestForTopic_WhenNullTopicGiven_ThenArgumentNullExceptionIsThrown()
    {
        ArgumentNullException? exception = Assert.Throws<ArgumentNullException>(() =>
            SnapshotsContainerBuilder<SnapshotStub>.ForTopic("localhost:9092", null!)
        );

        _ = await Assert.That(exception!.ParamName).IsEqualTo("topic");
    }
}
