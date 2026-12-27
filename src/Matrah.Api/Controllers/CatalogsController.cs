using Matrah.Domain.Accounting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Matrah.Api.Controllers;

[ApiController]
[Route("api/v1/catalogs")]
[Authorize(Policy = "AccountingTenant")]
public sealed class CatalogsController : ControllerBase
{
    [HttpGet("gib-codes")]
    public AccountingCodes GetCodes() => new(AccountingCatalog.Units, AccountingCatalog.VatRates, InvoiceVariants.Withholding, InvoiceVariants.Exemptions);
}

public sealed record AccountingCodes(IReadOnlyList<string> Units, IReadOnlyList<decimal> VatRates,
    IReadOnlyList<VatTreatment> Withholding, IReadOnlyList<VatTreatment> Exemptions);
