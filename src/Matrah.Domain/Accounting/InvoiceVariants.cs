using Matrah.Domain.Entities;

namespace Matrah.Domain.Accounting;

public sealed record VatTreatment(string Code, string Name, decimal Percent = 0);

public static class InvoiceVariants
{
    public static IReadOnlyList<VatTreatment> Withholding { get; } =
        Array.AsReadOnly(new VatTreatment[] { new("601", "Yapım işleri", 40m), new("604", "Yemek servis hizmeti", 50m) });
    public static IReadOnlyList<VatTreatment> Exemptions { get; } =
        Array.AsReadOnly(new VatTreatment[] { new("301", "Mal ihracatı"), new("302", "Hizmet ihracatı") });

    public static string ProfileCode(InvoiceProfile profile) => profile switch
    {
        InvoiceProfile.Commercial => "TICARIFATURA",
        InvoiceProfile.EArchive => "EARSIVFATURA",
        _ => "TEMELFATURA"
    };

    public static string TypeCode(InvoiceKind kind) => kind switch
    {
        InvoiceKind.Withholding => "TEVKIFAT",
        InvoiceKind.Exemption => "ISTISNA",
        InvoiceKind.Return => "IADE",
        _ => "SATIS"
    };

    public static decimal? WithholdingLimit(int year) => year switch
    {
        2024 => 6900m,
        2025 => 9900m,
        2026 => 12000m,
        _ => null
    };

    public static decimal[] AllocateWithholding(IReadOnlyList<InvoiceLine> lines, decimal percent)
    {
        var raw = lines.Select(line => line.VatAmount * percent / 100m).ToArray();
        var shares = raw.Select(amount => decimal.Floor(amount * 100m) / 100m).ToArray();
        var cents = (int)((InvoiceCalculator.RoundMoney(raw.Sum()) - shares.Sum()) * 100m);
        foreach (var index in Enumerable.Range(0, lines.Count).OrderByDescending(index => raw[index] - shares[index]).Take(cents))
            shares[index] += 0.01m;
        return shares;
    }
}
