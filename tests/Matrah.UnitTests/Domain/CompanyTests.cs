using Matrah.Domain.Entities;
using Matrah.Domain.ValueObjects;
using Xunit;

namespace Matrah.UnitTests.Domain;

public sealed class CompanyTests
{
    [Fact]
    public void Create_With_Tckn_Without_PersonName_Should_Fail()
    {
        var tckn = TaxNumber.Create("10000000146").Value;

        var result = Company.Create(
            tckn,
            "Ahmet Yılmaz Danışmanlık",
            "Seyhan",
            "Atatürk Cad.",
            "Seyhan",
            "Adana");

        Assert.True(result.IsFailure);
        Assert.Equal("Company.PersonNameRequired", result.Error!.Code);
    }

    [Fact]
    public void Create_With_Tckn_And_PersonName_Should_Succeed()
    {
        var tckn = TaxNumber.Create("10000000146").Value;

        var result = Company.Create(
            tckn,
            "Ahmet Yılmaz Danışmanlık",
            "Seyhan",
            "Atatürk Cad.",
            "Seyhan",
            "Adana",
            firstName: "Ahmet",
            lastName: "Yılmaz");

        Assert.True(result.IsSuccess);
        Assert.Equal("Ahmet", result.Value.FirstName);
        Assert.Equal("Yılmaz", result.Value.LastName);
    }
}
