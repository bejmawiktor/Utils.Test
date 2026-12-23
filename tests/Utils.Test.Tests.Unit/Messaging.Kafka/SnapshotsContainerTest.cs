using System.Text.Json;
using Confluent.Kafka;
using Moq;
using Utils.Test.Messaging.Kafka;

namespace Utils.Test.Tests.Unit.Messaging.Kafka;

internal class SnapshotsContainerTest
{
    private const string Topic = "groups.groups-state";

    private static TimeSpan ShortPublicationTimeout { get; } = TimeSpan.FromMilliseconds(200);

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
    public async Task TestSnapshots_WhenTopicAppearsAfterReadingStarts_ThenItsRecordsAreReturned()
    {
        SnapshotStub snapshot = new(Guid.NewGuid(), "first");
        Mock<IConsumer<string, string>> consumerMock =
            SnapshotsContainerTest.CreateFailingConsumerMock(
                ErrorCode.UnknownTopicOrPart,
                isTopicAssigned: true,
                snapshot
            );
        using SnapshotsContainer<SnapshotStub> snapshotsContainer = new(consumerMock.Object);

        _ = await Assert
            .That(snapshotsContainer.Snapshots.Select(published => published.Snapshot))
            .IsEquivalentTo([snapshot]);
    }

    [Test]
    public async Task TestSnapshots_WhenTopicAppearsButHoldsNoRecords_ThenNoneAreReturned()
    {
        Mock<IConsumer<string, string>> consumerMock =
            SnapshotsContainerTest.CreateFailingConsumerMock(
                ErrorCode.UnknownTopicOrPart,
                isTopicAssigned: true
            );
        using SnapshotsContainer<SnapshotStub> snapshotsContainer = new(
            consumerMock.Object,
            SnapshotsContainerTest.ShortPublicationTimeout
        );

        _ = await Assert.That(snapshotsContainer.Snapshots).IsEmpty();
    }

    [Test]
    public async Task TestSnapshots_WhenTopicNeverAppears_ThenEveryReadThrowsTimeoutException()
    {
        Mock<IConsumer<string, string>> consumerMock =
            SnapshotsContainerTest.CreateFailingConsumerMock(
                ErrorCode.UnknownTopicOrPart,
                isTopicAssigned: false
            );
        using SnapshotsContainer<SnapshotStub> snapshotsContainer = new(
            consumerMock.Object,
            SnapshotsContainerTest.ShortPublicationTimeout
        );

        TimeoutException? exception = Assert.Throws<TimeoutException>(() =>
            _ = snapshotsContainer.Snapshots
        );
        TimeoutException? repeatedException = Assert.Throws<TimeoutException>(() =>
            _ = snapshotsContainer.Snapshots
        );

        using (Assert.Multiple())
        {
            _ = await Assert.That(exception!.Message).Contains(SnapshotsContainerTest.Topic);
            _ = await Assert.That(repeatedException!.Message).IsEqualTo(exception!.Message);
        }
    }

    [Test]
    public async Task TestSnapshots_WhenTopicIsNeverAssignedWithoutAnError_ThenTimeoutExceptionIsThrown()
    {
        Mock<IConsumer<string, string>> consumerMock = SnapshotsContainerTest.CreateConsumerMock();
        _ = consumerMock.Setup(consumer => consumer.Assignment).Returns([]);
        _ = consumerMock
            .Setup(consumer => consumer.Subscription)
            .Returns([SnapshotsContainerTest.Topic]);
        using SnapshotsContainer<SnapshotStub> snapshotsContainer = new(
            consumerMock.Object,
            SnapshotsContainerTest.ShortPublicationTimeout
        );

        TimeoutException? exception = Assert.Throws<TimeoutException>(() =>
            _ = snapshotsContainer.Snapshots
        );

        _ = await Assert.That(exception!.Message).Contains(SnapshotsContainerTest.Topic);
    }

    [Test]
    public async Task TestSnapshots_WhenConsumingFailsForAnotherReason_ThenConsumeExceptionIsThrownAtOnce()
    {
        Mock<IConsumer<string, string>> consumerMock =
            SnapshotsContainerTest.CreateFailingConsumerMock(
                ErrorCode.TopicAuthorizationFailed,
                isTopicAssigned: false
            );
        using SnapshotsContainer<SnapshotStub> snapshotsContainer = new(consumerMock.Object);

        ConsumeException? exception = Assert.Throws<ConsumeException>(() =>
            _ = snapshotsContainer.Snapshots
        );

        consumerMock.Verify(consumer => consumer.Consume(It.IsAny<TimeSpan>()), Times.Once);

        _ = await Assert.That(exception!.Error.Code).IsEqualTo(ErrorCode.TopicAuthorizationFailed);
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

    private static Mock<IConsumer<string, string>> CreateFailingConsumerMock(
        ErrorCode errorCode,
        bool isTopicAssigned,
        params SnapshotStub[] snapshots
    )
    {
        Queue<ConsumeResult<string, string>> records = new(
            snapshots.Select(SnapshotsContainerTest.CreateRecord)
        );
        bool hasFailed = false;
        Mock<IConsumer<string, string>> consumerMock = new();
        _ = consumerMock
            .Setup(consumer => consumer.Consume(It.IsAny<TimeSpan>()))
            .Returns(() =>
            {
                if (!hasFailed)
                {
                    hasFailed = true;

                    throw new ConsumeException(
                        new ConsumeResult<byte[], byte[]>(),
                        new Error(errorCode)
                    );
                }

                return records.Count > 0 ? records.Dequeue() : null!;
            });
        _ = consumerMock
            .Setup(consumer => consumer.Assignment)
            .Returns(isTopicAssigned ? [new TopicPartition(SnapshotsContainerTest.Topic, 0)] : []);
        _ = consumerMock
            .Setup(consumer => consumer.Subscription)
            .Returns([SnapshotsContainerTest.Topic]);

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
