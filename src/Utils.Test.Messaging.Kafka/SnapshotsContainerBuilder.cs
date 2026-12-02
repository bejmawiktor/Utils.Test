using Confluent.Kafka;

namespace Utils.Test.Messaging.Kafka;

/// <summary>
/// Subscribes a container to a topic.
/// </summary>
/// <typeparam name="TSnapshot">The contract published on the topic.</typeparam>
public static class SnapshotsContainerBuilder<TSnapshot>
{
    /// <summary>
    /// Reads <paramref name="topic"/> from its beginning under a consumer group of its
    /// own, so one test's reading commits nothing for the next one. Auto-creation is off:
    /// a consumer must never conjure a topic its owner has not provisioned.
    /// </summary>
    /// <param name="bootstrapServers">The broker to connect to.</param>
    /// <param name="topic">The topic to read.</param>
    /// <returns>A container over a subscribed consumer.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="bootstrapServers"/> or <paramref name="topic"/> is <see langword="null"/>.
    /// </exception>
    public static SnapshotsContainer<TSnapshot> ForTopic(string bootstrapServers, string topic)
    {
        ArgumentNullException.ThrowIfNull(bootstrapServers);
        ArgumentNullException.ThrowIfNull(topic);

        IConsumer<string, string> consumer = new ConsumerBuilder<string, string>(
            new ConsumerConfig
            {
                BootstrapServers = bootstrapServers,
                GroupId = $"test-{Guid.NewGuid():N}",
                AutoOffsetReset = AutoOffsetReset.Earliest,
                EnableAutoCommit = false,
                AllowAutoCreateTopics = false,
            }
        ).Build();

        consumer.Subscribe(topic);

        return new SnapshotsContainer<TSnapshot>(consumer);
    }
}
