using Matrah.Domain.Accounting;
using Xunit;

namespace Matrah.UnitTests.Domain;

public sealed class InvoiceCalculatorTests
{
    [Fact]
    public void RoundsPositiveMidpointsAwayFromZero()
    {
        var price = new LinePrice(1m, 0.055m, 50m, 20m);

        var amount = Assert.Single(InvoiceCalculator.Calculate([price]));

        Assert.Equal(new LineAmounts(0.03m, 0.03m, 0.01m), amount);
    }

    [Fact]
    public void ReconcilesVatWithinEachRateAndBreaksTiesByLineOrder()
    {
        var amounts = InvoiceCalculator.Calculate([
            new LinePrice(1m, 0.03m, 0m, 20m),
            new LinePrice(1m, 0.03m, 0m, 20m),
            new LinePrice(1m, 0.06m, 0m, 10m),
            new LinePrice(1m, 0.06m, 0m, 10m)
        ]);

        Assert.Equal(new[] { 0.01m, 0m, 0.01m, 0m }, amounts.Select(a => a.Vat));
        Assert.Equal(0.02m, amounts.Sum(a => a.Vat));
    }

    [Fact]
    public void NeverAllocatesNegativeTaxToSmallLines()
    {
        var prices = Enumerable.Repeat(new LinePrice(1m, 0.03m, 0m, 20m), 10).ToArray();

        var amounts = InvoiceCalculator.Calculate(prices);

        Assert.All(amounts, line => Assert.InRange(line.Vat, 0m, 0.01m));
        Assert.Equal(0.06m, amounts.Sum(a => a.Vat));
    }
}
