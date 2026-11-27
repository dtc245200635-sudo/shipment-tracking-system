namespace PostalTracking.Core.Interfaces;

public interface IMessagePublisher
{
    Task PublishAsync<T>(string queueOrTopic, T message, CancellationToken cancellationToken = default) where T : class;
}
