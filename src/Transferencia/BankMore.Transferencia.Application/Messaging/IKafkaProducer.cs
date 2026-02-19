namespace BankMore.Transferencia.Application.Messaging;

public interface IKafkaProducer
{
    Task PublishAsync<T>(string topic, string key, T message, CancellationToken cancellationToken = default);
}
