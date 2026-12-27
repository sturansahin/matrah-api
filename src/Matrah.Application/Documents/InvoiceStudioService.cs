using System.Buffers.Binary;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Matrah.Application.Abstractions;
using Matrah.Domain.Common;
using Matrah.Domain.Entities;

namespace Matrah.Application.Documents;

public sealed record XsltTemplateRequest(
    [Required, StringLength(100)] string Name, [StringLength(100)] string? Heading,
    [StringLength(42)] string? Iban, [StringLength(140_000)] string? LogoBase64,
    [StringLength(32_000)] string? Stylesheet);
public sealed record XsltTemplateDto(Guid Id, string Name, string? Heading, string? Iban, string? LogoBase64, string? Stylesheet);
public sealed record InvoicePreviewStyle(string? Heading, string? Iban, string? LogoBase64, string? Stylesheet);
public sealed record LocalInvoiceRequest([Required, StringLength(2_000_000)] string Xml, Guid? TemplateId);
public sealed record LocalInvoicePreview(string Html, string TemplateSource, InvoiceSchemaReport Validation);

public sealed class InvoiceStudioService(IAccountingStore store, IInvoiceDocumentRenderer renderer)
{
    public async Task<IReadOnlyList<XsltTemplateDto>> ListAsync(Guid companyId, CancellationToken ct) =>
        (await store.ListXsltTemplatesAsync(companyId, ct)).Select(Map).ToArray();

    public async Task<Result<XsltTemplateDto>> SaveAsync(Guid companyId, Guid? id, XsltTemplateRequest request, CancellationToken ct)
    {
        var iban = string.IsNullOrWhiteSpace(request.Iban) ? null :
            string.Concat(request.Iban.Where(character => !char.IsWhiteSpace(character))).ToUpperInvariant();
        if (iban is not null && !Regex.IsMatch(iban, @"\ATR[0-9]{24}\z", RegexOptions.CultureInvariant))
            return Result<XsltTemplateDto>.Failure(DomainError.Validation("XsltTemplate.Iban", "TR ile başlayan 26 karakterlik IBAN girin."));

        var logo = string.IsNullOrWhiteSpace(request.LogoBase64) ? null : request.LogoBase64.Trim();
        if (logo is not null && !IsPngLogo(logo))
            return Result<XsltTemplateDto>.Failure(DomainError.Validation("XsltTemplate.Logo", "PNG logo en fazla 100 KB ve 1024 × 1024 olmalıdır."));

        var stylesheet = string.IsNullOrWhiteSpace(request.Stylesheet) ? null : request.Stylesheet.Trim();
        if (stylesheet is not null && !renderer.SupportsStylesheet(stylesheet))
            return Result<XsltTemplateDto>.Failure(DomainError.Validation("XsltTemplate.Stylesheet", "XSLT, stüdyonun güvenli şablon alt kümesiyle uyumlu değil."));

        var item = id is { } templateId
            ? await store.FindXsltTemplateAsync(companyId, templateId, ct)
            : new XsltTemplate { CompanyId = companyId };
        if (item is null)
            return Result<XsltTemplateDto>.Failure(Missing());
        item.Name = request.Name.Trim();
        item.Heading = string.IsNullOrWhiteSpace(request.Heading) ? null : request.Heading.Trim();
        item.Iban = iban;
        item.LogoBase64 = logo;
        item.Stylesheet = stylesheet;
        if (id is null)
            store.Add(item);
        await store.SaveAsync(ct);
        return Result<XsltTemplateDto>.Success(Map(item));
    }

    public async Task<Result> DeleteAsync(Guid companyId, Guid id, CancellationToken ct)
    {
        var item = await store.FindXsltTemplateAsync(companyId, id, ct);
        if (item is null)
            return Result.Failure(Missing());
        store.Remove(item);
        await store.SaveAsync(ct);
        return Result.Success();
    }

    public async Task<Result<LocalInvoicePreview>> PreviewAsync(Guid companyId, LocalInvoiceRequest request, CancellationToken ct)
    {
        var selected = await GetStyleAsync(companyId, request.TemplateId, ct);
        if (selected.IsFailure)
            return Result<LocalInvoicePreview>.Failure(selected.Error!);
        return renderer.PreviewLocal(request.Xml, selected.Value);
    }

    public async Task<Result<InvoicePreviewStyle?>> GetStyleAsync(Guid companyId, Guid? id, CancellationToken ct)
    {
        if (id is null)
            return Result<InvoicePreviewStyle?>.Success(null);
        var item = await store.FindXsltTemplateAsync(companyId, id.Value, ct);
        if (item is null)
            return Result<InvoicePreviewStyle?>.Failure(Missing());
        return Result<InvoicePreviewStyle?>.Success(new(item.Heading, item.Iban, item.LogoBase64, item.Stylesheet));
    }

    private static bool IsPngLogo(string value)
    {
        var buffer = new byte[105_000];
        if (!Convert.TryFromBase64String(value, buffer, out var size) || size is < 33 or > 102_400 ||
            !buffer.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) ||
            !buffer.AsSpan(12, 4).SequenceEqual("IHDR"u8))
            return false;
        return BinaryPrimitives.ReadUInt32BigEndian(buffer.AsSpan(16)) is > 0 and <= 1024 &&
               BinaryPrimitives.ReadUInt32BigEndian(buffer.AsSpan(20)) is > 0 and <= 1024;
    }

    private static XsltTemplateDto Map(XsltTemplate item) => new(item.Id, item.Name, item.Heading, item.Iban, item.LogoBase64, item.Stylesheet);
    private static DomainError Missing() => DomainError.NotFound("XsltTemplate.NotFound", "XSLT şablonu bulunamadı.");
}
