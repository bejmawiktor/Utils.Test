using System.Text.Json;
using Confluent.Kafka;
using Moq;
using Utils.Test.Messaging.Kafka;

namespace Utils.Test.Tests.Unit.Messaging.Kafka;

internal class SnapshotsContainerTest
{
    private record SnapshotStub(Guid Id, string Name);

    [Test]
    public async Task TestSnapshots_WhenTopicHoldsRecords_ThenTheyAreReturnedInOrder()
    {
        SnapshotStub firstSnapshot = new(Guid.NewGuid(), "first");
        SnapshotStub secondSnapshot = new(Guid.NewGuid(), "second");
        using SnapshotsContainer<SnapshotStub> snapshotsContainer =
            SnapshotsContainerTest.CreateContainer(firstSnapshot, secondSnapshot);

        IReadOnlyCollection<PublishedSnapshot<SnapshotStub>> snapshots =
            snapshotsContainer.Snapshots;

        using (Assert.Multiple())
        {
            _ = await Assert
                .That(snapshots.Select(snapshot => snapshot.Snapshot))
                .IsEquivalentTo([firstSnapshot, secondSnapshot]);
            _ = await Assert
                .That(snapshotsContainer.FirstSnapshot!.Snapshot)
                .IsEqualTo(firstSnapshot);
            _ = await Assert
                .That(snapshotsContainer.LastSnapshot!.Snapshot)
                .IsEqualTo(secondSnapshot);
        }
    }

    [Test]
    public async Task TestSnapshots_WhenRecordRead_ThenItCarriesTheKeyItWasPublishedUnder()
    {
        SnapshotStub snapshot = new(Guid.NewGuid(), "first");
        using SnapshotsContainer<SnapshotStub> snapshotsContainer =
            SnapshotsContainerTest.CreateContainer(snapshot);

        _ = await Assert
            .That(snapshotsContainer.FirstSnapshot!.Key)
            .IsEqualTo(snapshot.Id.ToString());
    }

    [Test]
    public async Task TestSnapshots_WhenReadTwice_ThenTopicIsConsumedOnce()
    {
        SnapshotStub snapshot = new(Guid.NewGuid(), "first");
        Mock<IConsumer<string, string>> consumerMock = SnapshotsContainerTest.CreateConsumerMock(
            snapshot
        );
        using SnapshotsContainer<SnapshotStub> snapshotsContainer = new(consumerMock.Object);

        _ = snapshotsContainer.Snapshots;
        _ = snapshotsContainer.Snapshots;

        using (Assert.Multiple())
        {
            _ = await Assert.That(snapshotsContainer.Snapshots).HasCount(1);
            consumerMock.Verify(
                consumer => consumer.Consume(It.IsAny<TimeSpan>()),
                Times.AtMost(4)
            );
        }
    }

    [Test]
    public async Task TestDispose_WhenCalled_ThenConsumerIsClosed()
    {
        Mock<IConsumer<string, string>> consumerMock = SnapshotsContainerTest.CreateConsumerMock();
        SnapshotsContainer<SnapshotStub> snapshotsContainer = new(consumerMock.Object);

        snapshotsContainer.Dispose();

        using (Assert.Multiple())
        {
            consumerMock.Verify(consumer => consumer.Close(), Times.Once);
            consumerMock.Verify(consumer => consumer.Dispose(), Times.Once);

            _ = await Assert.That(true).IsTrue();
        }
    }

    [Test]
    public async Task TestConstructor_WhenNullConsumerGiven_ThenArgumentNullExceptionIsThrown()
    {
        ArgumentNullException? exception = Assert.Throws<ArgumentNullException>(() =>
            new SnapshotsContainer<SnapshotStub>(null!)
        );

        _ = await Assert.That(exception!.ParamName).IsEqualTo("consumer");
    }

    private static SnapshotsContainer<SnapshotStub> CreateContainer(
        params SnapshotStub[] snapshots
    ) => new(SnapshotsContainerTest.CreateConsumerMock(snapshots).Object);

    private static Mock<IConsumer<string, string>> CreateConsumerMock(
        params SnapshotStub[] snapshots
    )
    {
        Queue<ConsumeResult<string, string>?> records = new([
            .. snapshots.Select(SnapshotsContainerTest.CreateRecord),
            null,
            null,
            null,
        ]);
        Mock<IConsumer<string, string>> consumerMock = new();
        _ = consumerMock
            .Setup(consumer => consumer.Consume(It.IsAny<TimeSpan>()))
            .Returns(() => records.Count > 0 ? records.Dequeue() : null);

        return consumerMock;
    }

    private static ConsumeResult<string, string> CreateRecord(SnapshotStub snapshot) =>
        new()
        {
            Message = new Message<string, string>
            {
                Key = snapshot.Id.ToString(),
                Value = JsonSerializer.Serialize(snapshot),
            },
        };
}
