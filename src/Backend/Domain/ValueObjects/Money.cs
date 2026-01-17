namespace Domain.ValueObjects;

public record Money(decimal Amount, string Currency = "USD")
{
    public static Money Create(decimal amount, string currency = "USD")
    {
        if (amount < 0)
            throw new ArgumentException("Amount cannot be negative", nameof(amount));

        return new Money(amount, currency);
    }
}
