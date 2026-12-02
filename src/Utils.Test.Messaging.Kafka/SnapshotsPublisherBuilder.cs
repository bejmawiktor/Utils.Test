using JasperFx.Resources;
using Microsoft.Extensions.Hosting;
using Wolverine;
using Wolverine.Kafka;

namespace Utils.Test.Messaging.Kafka;

/// <summary>
/// Starts the host that owns an inbound topic.
/// </summary>
/// <typeparam name="TSnapshot">The contract published on the topic.</typeparam>
public static class SnapshotsPublisherBuilder<TSnapshot>
    where TSnapshot : class
{
    /// <summary>
    /// Provisions <paramref name="topic"/> compacted and returns a publisher for it.
    /// Build this before the host under test: the consumer runs with auto-creation off,
    /// so without the owner creating the topic first its listener has nothing to attach
    /// to — exactly as in production.
    /// </summary>
    /// <param name="bootstrapServers">The broker to connect to.</param>
    /// <param name="topic">The topic to own.</param>
    /// <param name="keySelector">Reads the entity id a snapshot is keyed by.</param>
    /// <param name="partitions">The topic's partition count.</param>
    /// <returns>A publisher over a started host.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="bootstrapServers"/>, <paramref name="topic"/> or
    /// <paramref name="keySelector"/> is <see langword="null"/>.
    /// </exception>
    public static async Task<SnapshotsPublisher<TSnapshot>> ForTopicAsync(
        string bootstrapServers,
        string topic,
        Func<TSnapshot, string> keySelector,
        int partitions = 3
    )
    {
        ArgumentNullException.ThrowIfNull(bootstrapServers);
        ArgumentNullException.ThrowIfNull(topic);
        ArgumentNullException.ThrowIfNull(keySelector);

        IHost host = await Host.CreateDefaultBuilder()
            .ConfigureServices(services => services.AddResourceSetupOnStartup())
            .UseWolverine(options =>
            {
                _ = options.UseKafka(bootstrapServers);
                _ = options
                    .PublishMessage<TSnapshot>()
                    .ToKafkaTopic(topic)
                    .Specification(specification =>
                    {
                        specification.NumPartitions = partitions;
                        specification.ReplicationFactor = 1;
                        specification.Configs = new Dictionary<string, string>
                        {
                            ["cleanup.policy"] = "compact",
                        };
                    });
            })
            .StartAsync();

        return new SnapshotsPublisher<TSnapshot>(host, keySelector);
    }
}
