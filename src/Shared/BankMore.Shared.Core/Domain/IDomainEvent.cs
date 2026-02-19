namespace BankMore.Shared.Core.Domain;

public interface IDomainEvent
{
    DateTime OccurredOn => DateTime.UtcNow;
    string EventType => GetType().Name;
    Guid EventId => Guid.NewGuid();
}
