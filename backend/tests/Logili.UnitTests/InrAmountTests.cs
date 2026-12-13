using Logili.Domain.Catalog;

namespace Logili.UnitTests;

public sealed class InrAmountTests
{
    [Fact]
    public void SalePriceRoundTripsInWholePaise()
    {
        var price = InrAmount.FromRupees(9_000_000.01m);
        Assert.Equal(900_000_001L, price.Paise);
        Assert.Equal(9_000_000.01m, price.Rupees);
    }

    [Fact]
    public void RejectsSilentRoundingNegativePricesAndOverflow()
    {
        Assert.Throws<ArgumentException>(() => InrAmount.FromRupees(1.001m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new InrAmount(-1));
        Assert.Throws<OverflowException>(() => InrAmount.FromRupees(long.MaxValue));
    }
}
