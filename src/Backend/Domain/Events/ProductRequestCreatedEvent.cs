namespace Domain.Events;

public record ProductRequestCreatedEvent(
    Guid RequestId,
    Guid ProductId,
    string UserEmail,
    string UserName,
    decimal SuggestedPrice
);
