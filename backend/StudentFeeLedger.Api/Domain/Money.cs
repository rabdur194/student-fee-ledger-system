// Domain/Money.cs
// Money is ALWAYS whole Taka. Never double. Never float.

namespace StudentFeeLedger.Api.Domain;

// 'record' = a small value that is compared by its VALUE, not by its memory address.
// Money(100) == Money(100) is true, even if they are two different objects.
public record Money
{
    // The amount in whole Taka. 'long' = big whole number, exact.
   
    public long Amount { get; private set; }

    // Constructor = the ONLY way to create a Money.
    // This is where we enforce the rule.
    public Money(long amount)
    {
        // Rule: Money can be 0 (fully paid), but never negative.
        // If someone tries Money(-100), we crash HERE, not later as a wrong receipt.
        if (amount < 0)
            throw new ArgumentException("Money cannot be negative.");

        Amount = amount;
    }

    // Create Money(0) easily: Money.Zero
    public static Money Zero => new Money(0);

    // Add two Money values. Returns a NEW Money, does NOT change the old one.
    // Example: Money(1000).Add(Money(500)) = Money(1500)
    public Money Add(Money other)
    {
        return new Money(Amount + other.Amount);
    }

    // Subtract. Returns a NEW Money.
    // Example: Money(4500).Subtract(Money(1000)) = Money(3500)
    // If result would be negative, constructor throws. That's good - it means "overpaid".
    public Money Subtract(Money other)
    {
        return new Money(Amount - other.Amount);
    }

    // Helper: Is this amount greater than another?
    // Example: if (due.IsGreaterThan(paid)) ...
    public bool IsGreaterThan(Money other)
    {
        return Amount > other.Amount;
    }

    // Helper: Is this zero? Fully paid?
    public bool IsZero => Amount == 0;

    // When we print Money, it will show nicely: Money(3500) -> "3500"
    public override string ToString()
    {
        return Amount.ToString();
    }
}