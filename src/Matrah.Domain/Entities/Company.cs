using Matrah.Domain.Common;
using Matrah.Domain.Enums;
using Matrah.Domain.ValueObjects;

namespace Matrah.Domain.Entities;

public sealed class Company : BaseEntity
{
    private Company() { } // EF Core

    public string TaxNumber { get; private set; } = string.Empty;
    public TaxIdType TaxIdType { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? FirstName { get; private set; }
    public string? LastName { get; private set; }
    public string TaxOffice { get; private set; } = string.Empty;
    public string? MersisNo { get; private set; }
    public string? TradeRegistryNo { get; private set; }
    public string Address { get; private set; } = string.Empty;
    public string District { get; private set; } = string.Empty;
    public string City { get; private set; } = string.Empty;
    public string Country { get; private set; } = "Türkiye";
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public string? Website { get; private set; }
    public string? Iban { get; private set; }
    public string? GibAlias { get; private set; }

    public ICollection<User> Users { get; private set; } = new List<User>();

    public static Result<Company> Create(
        TaxNumber taxNumber,
        string title,
        string taxOffice,
        string address,
        string district,
        string city,
        string? firstName = null,
        string? lastName = null,
        string? email = null,
        string? phone = null,
        string? country = null)
    {
        if (taxNumber.Type == TaxIdType.Tckn &&
            (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName)))
        {
            return Result<Company>.Failure(
                DomainError.Validation(
                    "Company.PersonNameRequired",
                    "Şahıs şirketleri (TCKN) için UBL-TR standardı gereği Ad ve Soyad alanları zorunludur."));
        }

        var company = new Company
        {
            TaxNumber = taxNumber.Value,
            TaxIdType = taxNumber.Type,
            Title = title.Trim(),
            FirstName = firstName?.Trim(),
            LastName = lastName?.Trim(),
            TaxOffice = taxOffice.Trim(),
            Address = address.Trim(),
            District = district.Trim(),
            City = city.Trim(),
            Country = string.IsNullOrWhiteSpace(country) ? "Türkiye" : country.Trim(),
            Email = email?.Trim().ToLowerInvariant(),
            Phone = phone?.Trim(),
            GibAlias = $"urn:mail:defaultpk@{taxNumber.Value}.matrah.local"
        };

        return Result<Company>.Success(company);
    }

    public Result UpdateProfile(
        string title,
        string taxOffice,
        string address,
        string district,
        string city,
        string? firstName,
        string? lastName,
        string? mersisNo,
        string? tradeRegistryNo,
        string? email,
        string? phone,
        string? website,
        string? iban,
        string? gibAlias)
    {
        if (TaxIdType == TaxIdType.Tckn &&
            (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName)))
        {
            return Result.Failure(
                DomainError.Validation(
                    "Company.PersonNameRequired",
                    "Şahıs şirketleri (TCKN) için Ad ve Soyad alanları boş bırakılamaz."));
        }

        Title = title.Trim();
        TaxOffice = taxOffice.Trim();
        Address = address.Trim();
        District = district.Trim();
        City = city.Trim();
        FirstName = firstName?.Trim();
        LastName = lastName?.Trim();
        MersisNo = mersisNo?.Trim();
        TradeRegistryNo = tradeRegistryNo?.Trim();
        Email = email?.Trim().ToLowerInvariant();
        Phone = phone?.Trim();
        Website = website?.Trim();
        Iban = iban?.Replace(" ", string.Empty).Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(gibAlias))
            GibAlias = gibAlias.Trim();

        UpdatedAtUtc = DateTime.UtcNow;
        return Result.Success();
    }
}
