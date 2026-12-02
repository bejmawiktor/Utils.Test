using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Wolverine;

namespace Utils.Test.Messaging.Kafka;

/// <summary>
/// Stands in for the service that owns an inbound topic: it provisions the topic and
/// publishes snapshots onto it, so the consumer under test receives them the way it
/// does in production.
/// </summary>
/// <typeparam name="TSnapshot">The contract published on the topic.</typeparam>
public class SnapshotsPublisher<TSnapshot> : IDisposable
    where TSnapshot : class
{
    private IHost Host { get; }
    private Func<TSnapshot, string> KeySelector { get; }

    /// <summary>
    /// Initializes a publisher over <paramref name="host"/>.
    /// </summary>
    /// <param name="host">The host wired to the topic.</param>
    /// <param name="keySelector">Reads the entity id a snapshot is keyed by.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="host"/> or <paramref name="keySelector"/> is <see langword="null"/>.
    /// </exception>
    public SnapshotsPublisher(IHost host, Func<TSnapshot, string> keySelector)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(keySelector);

        this.Host = host;
        this.KeySelector = keySelector;
    }

    /// <summary>
    /// Publishes a snapshot, keyed by its entity id so one entity's records keep their
    /// order within a partition.
    /// </summary>
    /// <param name="snapshot">The snapshot to publish.</param>
    /// <returns>A task that completes once the record is published.</returns>
    public ValueTask PublishAsync(TSnapshot snapshot) =>
        this
            .Host.Services.GetRequiredService<IMessageBus>()
            .PublishAsync(
                snapshot,
                new DeliveryOptions { PartitionKey = this.KeySelector(snapshot) }
            );

    /// <summary>
    /// Stops the host standing in for the owning service.
    /// </summary>
    public void Dispose()
    {
        this.Host.Dispose();

        GC.SuppressFinalize(this);
    }
}
