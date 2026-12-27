using Matrah.Domain.Common;

namespace Matrah.Domain.Entities;

public sealed class XsltTemplate : BaseEntity
{
    public Guid CompanyId { get; init; }
    public string Name { get; set; } = "";
    public string? Heading { get; set; }
    public string? Iban { get; set; }
    public string? LogoBase64 { get; set; }
    public string? Stylesheet { get; set; }
}
