namespace Matrah.Domain.Accounting;

public static class AccountingCatalog
{
    public static IReadOnlyList<string> Units { get; } =
        Array.AsReadOnly(new[] { "C62", "KGM", "MTR", "MTK", "LTR", "HUR", "DAY", "MON", "SET", "BX" });

    public static IReadOnlyList<decimal> VatRates { get; } =
        Array.AsReadOnly(new[] { 0m, 1m, 10m, 20m });
}

public readonly record struct LinePrice(decimal Quantity, decimal UnitPrice, decimal DiscountRate, decimal VatRate);
public readonly record struct LineAmounts(decimal Discount, decimal Net, decimal Vat);

public static class InvoiceCalculator
{
    public static decimal RoundMoney(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);

    public static LineAmounts[] Calculate(IReadOnlyList<LinePrice> prices)
    {
        var amounts = new LineAmounts[prices.Count];
        var rawVat = new decimal[prices.Count];
        for (var index = 0; index < prices.Count; index++)
        {
            var line = prices[index];
            var gross = RoundMoney(line.Quantity * line.UnitPrice);
            var discount = RoundMoney(gross * line.DiscountRate / 100m);
            var net = gross - discount;
            rawVat[index] = net * line.VatRate / 100m;
            amounts[index] = new LineAmounts(discount, net, decimal.Floor(rawVat[index] * 100m) / 100m);
        }

        // Reconcile each VAT rate independently, with line order breaking ties.
        foreach (var group in Enumerable.Range(0, prices.Count).GroupBy(index => prices[index].VatRate))
        {
            var cents = (int)((RoundMoney(group.Sum(index => rawVat[index])) - group.Sum(index => amounts[index].Vat)) * 100m);
            foreach (var index in group.OrderByDescending(index => rawVat[index] - amounts[index].Vat).Take(cents))
                amounts[index] = amounts[index] with { Vat = amounts[index].Vat + 0.01m };
        }

        return amounts;
    }
}
