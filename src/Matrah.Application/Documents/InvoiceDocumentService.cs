using System.Text.Json;
using Matrah.Application.Abstractions;
using Matrah.Application.Services;
using Matrah.Domain.Accounting;
using Matrah.Domain.Common;
using Matrah.Domain.Entities;

namespace Matrah.Application.Documents;

public sealed class InvoiceDocumentService(IAccountingStore store, IUnitOfWork unitOfWork, IInvoiceDocumentRenderer renderer, InvoiceStudioService studio)
{
    public async Task<Result<InvoiceDocument>> GetAsync(Guid companyId, Guid id, CancellationToken ct, Guid? templateId = null)
    {
        var invoice = await store.FindInvoiceAsync(companyId, id, ct);
        if (invoice is null)
            return Result<InvoiceDocument>.Failure(SalesInvoiceService.InvoiceMissing());
        if (invoice.Status != InvoiceStatus.Finalized || invoice.InvoiceNumber is null || invoice.Ettn is null)
            return Result<InvoiceDocument>.Failure(DomainError.Conflict("Invoice.DocumentRequiresFinalization", "Belge için faturayı kesinleştirin."));

        var usedCurrentParties = invoice.DocumentPartiesJson is null;
        InvoiceParties parties;
        if (invoice.DocumentPartiesJson is { } storedParties)
        {
            parties = JsonSerializer.Deserialize<InvoiceParties>(storedParties)!;
        }
        else
        {
            var company = await unitOfWork.Companies.GetByIdAsync(companyId, ct);
            var account = await store.FindAccountAsync(companyId, invoice.AccountId, ct);
            if (company is null || account is null)
                return Result<InvoiceDocument>.Failure(AccountingCatalogService.AccountMissing());
            parties = InvoiceParties.Capture(company, account);
        }

        var style = await studio.GetStyleAsync(companyId, templateId, ct);
        if (style.IsFailure)
            return Result<InvoiceDocument>.Failure(style.Error!);
        var xml = UblInvoiceBuilder.Build(invoice, parties, renderer.StylesheetBase64);
        return Result<InvoiceDocument>.Success(new(invoice.InvoiceNumber, xml, renderer.Render(xml, style.Value),
            renderer.Validate(xml), usedCurrentParties, InvoiceVariants.ProfileCode(invoice.Profile), InvoiceVariants.TypeCode(invoice.Kind)));
    }
}
