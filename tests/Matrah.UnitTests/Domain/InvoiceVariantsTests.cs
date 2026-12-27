using Matrah.Domain.Accounting;
using Matrah.Domain.Entities;
using Xunit;

namespace Matrah.UnitTests.Domain;

public sealed class InvoiceVariantsTests
{
    [Fact]
    public void WithholdingSharesReconcileToOneRoundedDocumentTotal()
    {
        InvoiceLine[] lines =
        [
            new() { VatAmount = 0.01m },
            new() { VatAmount = 0.01m },
            new() { VatAmount = 0.02m },
        ];

        var result = InvoiceVariants.AllocateWithholding(lines, 40m);

        Assert.Equal(0.02m, result.Sum());
        Assert.Equal(0.01m, result[0]);
        Assert.Equal(0m, result[1]);
        Assert.Equal(0.01m, result[2]);
    }

    [Fact]
    public void DemoYearLimitsAreExplicit()
    {
        Assert.Equal(12000m, InvoiceVariants.WithholdingLimit(2026));
        Assert.Null(InvoiceVariants.WithholdingLimit(2030));
    }
}
