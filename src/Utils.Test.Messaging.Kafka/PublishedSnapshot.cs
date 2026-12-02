namespace Utils.Test.Messaging.Kafka;

/// <summary>
/// A record read off a topic: the key it was published under and the snapshot itself.
/// </summary>
/// <typeparam name="TSnapshot">The contract published on the topic.</typeparam>
/// <param name="Key">The record's key, which for a snapshot is the entity's id.</param>
/// <param name="Snapshot">The deserialized snapshot.</param>
public record PublishedSnapshot<TSnapshot>(string Key, TSnapshot Snapshot);
