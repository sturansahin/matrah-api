using Matrah.Application.DTOs.Auth;
using Matrah.Application.DTOs.Company;
using Matrah.Application.Validation;
using Xunit;

namespace Matrah.UnitTests.Application;

public sealed class ValidatorTests
{
    [Fact]
    public void RegisterValidator_Should_Reject_Weak_Password()
    {
        var validator = new RegisterCompanyRequestValidator();
        var req = new RegisterCompanyRequest(
            TaxNumber: "1234567890",
            CompanyTitle: "Matrah A.Ş.",
            TaxOffice: "Seyhan",
            Address: "Merkez",
            District: "Seyhan",
            City: "Adana",
            FirstName: null,
            LastName: null,
            CompanyEmail: null,
            Phone: null,
            AdminFullName: "Turan Şahin",
            AdminEmail: "admin@matrah.test",
            Password: "weak");

        var result = validator.Validate(req);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(req.Password));
    }

    [Fact]
    public void RegisterValidator_Should_Require_FirstAndLastName_For_Tckn()
    {
        var validator = new RegisterCompanyRequestValidator();
        var req = new RegisterCompanyRequest(
            TaxNumber: "10000000146",
            CompanyTitle: "Ahmet Yılmaz Şahıs İşletmesi",
            TaxOffice: "Seyhan",
            Address: "Merkez",
            District: "Seyhan",
            City: "Adana",
            FirstName: null,
            LastName: null,
            CompanyEmail: null,
            Phone: null,
            AdminFullName: "Ahmet Yılmaz",
            AdminEmail: "ahmet@matrah.test",
            Password: "StrongPass1");

        var result = validator.Validate(req);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(req.FirstName));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(req.LastName));
    }

    [Theory]
    [InlineData("TR33 0006 1005 1978 6457 8413 26", true)]
    [InlineData("DE89370400440532013000", false)]
    [InlineData("TR123", false)]
    public void CompanyProfileValidator_Should_Validate_Tr_Iban(string iban, bool expectedValid)
    {
        var validator = new UpdateCompanyProfileRequestValidator();
        var req = new UpdateCompanyProfileRequest(
            Title: "Matrah Teknoloji A.Ş.",
            TaxOffice: "Seyhan",
            Address: "Atatürk Bulvarı",
            District: "Seyhan",
            City: "Adana",
            FirstName: null,
            LastName: null,
            MersisNo: "0123456789012345",
            TradeRegistryNo: "12345",
            Email: "info@matrah.test",
            Phone: "+905551112233",
            Website: "https://matrah.local",
            Iban: iban,
            GibAlias: null);

        var result = validator.Validate(req);
        Assert.Equal(expectedValid, result.IsValid);
    }
}
