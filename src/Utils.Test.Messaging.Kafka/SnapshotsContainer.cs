using System.Text.Json;
using Confluent.Kafka;

namespace Utils.Test.Messaging.Kafka;

/// <summary>
/// Reads a topic to its end and hands the records to a test. It is to a topic what an
/// events container is to a dispatcher: the test asserts on what the service actually
/// published, through the broker.
/// </summary>
/// <typeparam name="TSnapshot">The contract published on the topic.</typeparam>
public class SnapshotsContainer<TSnapshot> : IDisposable
{
    private static TimeSpan DefaultPublicationTimeout { get; } = TimeSpan.FromSeconds(30);
    private static JsonSerializerOptions SerializerOptions { get; } =
        new() { PropertyNameCaseInsensitive = true };

    private readonly List<PublishedSnapshot<TSnapshot>> snapshots;

    private IConsumer<string, string> Consumer { get; }
    private TimeSpan PublicationTimeout { get; }
    private bool IsTopicRead { get; set; }

    // An assigned topic can be empty, so having no records does not make it unavailable.
    private bool IsTopicAvailable => this.snapshots.Count > 0 || this.Consumer.Assignment.Count > 0;

    /// <summary>
    /// Gets every record on the topic, in the order read. Reading this is what consumes
    /// the topic, and it waits for records to arrive, because publication returns before
    /// the consumer sees them. A topic the broker does not know yet is waited for as well:
    /// provisioning also returns before the broker's metadata catches up.
    /// </summary>
    /// <exception cref="TimeoutException">The topic never became available.</exception>
    public IReadOnlyCollection<PublishedSnapshot<TSnapshot>> Snapshots
    {
        get
        {
            this.ReadTopic();

            return this.snapshots.AsReadOnly();
        }
    }

    /// <summary>
    /// Gets the first record on the topic, or <see langword="null"/> when nothing was
    /// published.
    /// </summary>
    public PublishedSnapshot<TSnapshot>? FirstSnapshot => this.Snapshots.FirstOrDefault();

    /// <summary>
    /// Gets the last record on the topic, which for a compacted topic is the entity's
    /// current state.
    /// </summary>
    public PublishedSnapshot<TSnapshot>? LastSnapshot => this.Snapshots.LastOrDefault();

    /// <summary>
    /// Initializes a container reading through <paramref name="consumer"/>.
    /// </summary>
    /// <param name="consumer">A consumer already subscribed to the topic.</param>
    /// <exception cref="ArgumentNullException"><paramref name="consumer"/> is <see langword="null"/>.</exception>
    public SnapshotsContainer(IConsumer<string, string> consumer)
        : this(consumer, SnapshotsContainer<TSnapshot>.DefaultPublicationTimeout) { }

    internal SnapshotsContainer(IConsumer<string, string> consumer, TimeSpan publicationTimeout)
    {
        ArgumentNullException.ThrowIfNull(consumer);

        this.Consumer = consumer;
        this.PublicationTimeout = publicationTimeout;
        this.snapshots = [];
    }

    private void ReadTopic()
    {
        if (this.IsTopicRead)
        {
            return;
        }

        DateTime deadline = DateTime.UtcNow.Add(this.PublicationTimeout);
        int emptyPolls = 0;

        while (DateTime.UtcNow < deadline && (this.snapshots.Count == 0 || emptyPolls < 3))
        {
            ConsumeResult<string, string>? record = this.ConsumeRecord();

            if (record is null)
            {
                emptyPolls++;

                continue;
            }

            emptyPolls = 0;

            this.Add(record);
        }

        this.EnsureTopicAvailable();

        this.IsTopicRead = true;
    }

    private ConsumeResult<string, string>? ConsumeRecord()
    {
        try
        {
            return this.Consumer.Consume(TimeSpan.FromSeconds(1));
        }
        catch (ConsumeException exception) when (this.IsTopicAwaited(exception.Error))
        {
            return null;
        }
    }

    private bool IsTopicAwaited(Error error) =>
        error.Code == ErrorCode.UnknownTopicOrPart && this.snapshots.Count == 0;

    private void EnsureTopicAvailable()
    {
        if (this.IsTopicAvailable)
        {
            return;
        }

        string topic = string.Join(", ", this.Consumer.Subscription);
        double timeout = this.PublicationTimeout.TotalSeconds;

        throw new TimeoutException(
            $"Topic {topic} did not become available within {timeout} seconds."
        );
    }

    private void Add(ConsumeResult<string, string> record) =>
        this.snapshots.Add(
            new PublishedSnapshot<TSnapshot>(
                record.Message.Key,
                JsonSerializer.Deserialize<TSnapshot>(
                    record.Message.Value,
                    SnapshotsContainer<TSnapshot>.SerializerOptions
                )!
            )
        );

    /// <summary>
    /// Closes the consumer.
    /// </summary>
    public void Dispose()
    {
        this.Consumer.Close();
        this.Consumer.Dispose();

        GC.SuppressFinalize(this);
    }
}
