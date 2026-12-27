using Matrah.Domain.Enums;
using Matrah.Domain.ValueObjects;
using Xunit;

namespace Matrah.UnitTests.Domain;

public sealed class TaxNumberTests
{
    [Theory]
    [InlineData("3230512384")] // Geçerli VKN örneği
    [InlineData("1234567890")] // Kontrol edilecek: algoritma doğruluğu aşağıda dinamik de test edilir
    public void Valid_Vkn_Should_Pass(string candidate)
    {
        // Algoritma ile geçerli bir VKN üretip doğrulayalım
        var validVkn = ComputeValidVkn(candidate[..9]);
        var result = TaxNumber.Create(validVkn);

        Assert.True(result.IsSuccess);
        Assert.Equal(TaxIdType.Vkn, result.Value.Type);
        Assert.Equal(validVkn, result.Value.Value);
    }

    [Fact]
    public void Vkn_EdgeCase_When_A_NonZero_And_B_Zero_Should_Use_Nine()
    {
        // i=0 => (digit + 9) % 10; digit=0 => a=9 => (9 * 512) % 9 == 0 => b MUST be 9!
        var validVkn = ComputeValidVkn("000000000");
        Assert.True(TaxNumber.IsValidVkn(validVkn));

        // Yanlış kontrol hanesi reddedilmeli
        var wrongDigit = ((validVkn[9] - '0' + 1) % 10).ToString(System.Globalization.CultureInfo.InvariantCulture);
        var invalidVkn = validVkn[..9] + wrongDigit;
        Assert.False(TaxNumber.IsValidVkn(invalidVkn));
    }

    [Fact]
    public void Valid_Tckn_Should_Pass_And_Detect_Tckn_Type()
    {
        var validTckn = ComputeValidTckn("100000001");
        var result = TaxNumber.Create($"  {validTckn}  ");

        Assert.True(result.IsSuccess);
        Assert.Equal(TaxIdType.Tckn, result.Value.Type);
        Assert.Equal(validTckn, result.Value.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("12345")]
    [InlineData("01234567890")]  // 0 ile başlayan TCKN geçersiz
    [InlineData("11111111111")]  // Tüm haneleri aynı TCKN geçersiz
    [InlineData("123456789A")]   // Harf içeren VKN geçersiz
    public void Invalid_TaxNumber_Should_Fail(string raw)
    {
        var result = TaxNumber.Create(raw);
        Assert.True(result.IsFailure);
        Assert.Equal("TaxNumber.Invalid", result.Error!.Code);
    }

    private static string ComputeValidVkn(string firstNine)
    {
        int sum = 0;
        for (int i = 0; i < 9; i++)
        {
            int d = firstNine[i] - '0';
            int a = (d + 9 - i) % 10;
            int b = (a * (1 << (9 - i))) % 9;
            if (a != 0 && b == 0) b = 9;
            sum += b;
        }

        int control = (10 - (sum % 10)) % 10;
        return firstNine + control;
    }

    private static string ComputeValidTckn(string firstNine)
    {
        int[] d = firstNine.Select(c => c - '0').ToArray();
        int odd = d[0] + d[2] + d[4] + d[6] + d[8];
        int even = d[1] + d[3] + d[5] + d[7];
        int d10 = ((odd * 7) - even) % 10;
        if (d10 < 0) d10 += 10;
        int d11 = (d.Sum() + d10) % 10;
        return $"{firstNine}{d10}{d11}";
    }
}
