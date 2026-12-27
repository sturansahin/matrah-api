using Matrah.Domain.Common;
using Matrah.Domain.Enums;

namespace Matrah.Domain.ValueObjects;

/// <summary>
/// Türkiye 10 haneli VKN (Vergi Kimlik Numarası) ve 11 haneli TCKN (T.C. Kimlik Numarası)
/// doğrulama algoritmalarını uygulayan değişmez (immutable) Value Object.
/// </summary>
public sealed record TaxNumber
{
    public string Value { get; }
    public TaxIdType Type { get; }

    private TaxNumber(string value, TaxIdType type)
    {
        Value = value;
        Type = type;
    }

    public static Result<TaxNumber> Create(string? rawValue)
    {
        var normalized = rawValue?.Trim() ?? string.Empty;

        if (normalized.Length == 10 && IsValidVkn(normalized))
            return Result<TaxNumber>.Success(new TaxNumber(normalized, TaxIdType.Vkn));

        if (normalized.Length == 11 && IsValidTckn(normalized))
            return Result<TaxNumber>.Success(new TaxNumber(normalized, TaxIdType.Tckn));

        return Result<TaxNumber>.Failure(
            DomainError.Validation(
                "TaxNumber.Invalid",
                "Geçersiz VKN/TCKN. Tüzel kişiler için 10 haneli geçerli VKN, gerçek kişiler için 11 haneli geçerli TCKN girilmelidir."));
    }

    public static bool IsValid(string? rawValue) => Create(rawValue).IsSuccess;

    public static bool IsValidVkn(string vkn)
    {
        if (string.IsNullOrEmpty(vkn) || vkn.Length != 10)
            return false;

        int sum = 0;
        for (int i = 0; i < 9; i++)
        {
            if (vkn[i] is < '0' or > '9')
                return false;

            int digit = vkn[i] - '0';
            int a = (digit + 9 - i) % 10;
            int b = (a * (1 << (9 - i))) % 9;

            // Kritik VKN istisnası: a != 0 ve b == 0 ise b = 9 alınır.
            if (a != 0 && b == 0)
                b = 9;

            sum += b;
        }

        if (vkn[9] is < '0' or > '9')
            return false;

        int expectedControl = (10 - (sum % 10)) % 10;
        return expectedControl == (vkn[9] - '0');
    }

    public static bool IsValidTckn(string tckn)
    {
        if (string.IsNullOrEmpty(tckn) || tckn.Length != 11)
            return false;

        if (tckn[0] == '0')
            return false;

        Span<int> digits = stackalloc int[11];
        bool allSame = true;
        for (int i = 0; i < 11; i++)
        {
            if (tckn[i] is < '0' or > '9')
                return false;

            digits[i] = tckn[i] - '0';
            if (i > 0 && digits[i] != digits[0])
                allSame = false;
        }

        if (allSame)
            return false;

        int oddSum = digits[0] + digits[2] + digits[4] + digits[6] + digits[8];
        int evenSum = digits[1] + digits[3] + digits[5] + digits[7];

        int digit10 = ((oddSum * 7) - evenSum) % 10;
        if (digit10 < 0)
            digit10 += 10;

        if (digits[9] != digit10)
            return false;

        int firstTenSum = 0;
        for (int i = 0; i < 10; i++)
            firstTenSum += digits[i];

        return digits[10] == (firstTenSum % 10);
    }

    public override string ToString() => Value;
}
