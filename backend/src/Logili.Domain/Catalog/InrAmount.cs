namespace Logili.Domain.Catalog;

/// <summary>Non-negative INR amounts stored as whole paise. Billing period belongs to the listing.</summary>
public readonly record struct InrAmount
{
    public long Paise { get; }

    public InrAmount(long paise)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(paise);
        Paise = paise;
    }

    public decimal Rupees => Paise / 100m;

    public static InrAmount FromRupees(decimal rupees)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(rupees);
        var paise = checked(rupees * 100m);
        if (paise != decimal.Truncate(paise))
            throw new ArgumentException("Amounts must be whole paise.", nameof(rupees));

        return new InrAmount(checked((long)paise));
    }
}
