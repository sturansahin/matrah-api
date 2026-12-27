using FluentValidation;
using Matrah.Application.DTOs.Auth;
using Matrah.Domain.ValueObjects;

namespace Matrah.Application.Validation;

public sealed class RegisterCompanyRequestValidator : AbstractValidator<RegisterCompanyRequest>
{
    public RegisterCompanyRequestValidator()
    {
        RuleFor(x => x.TaxNumber)
            .NotEmpty().WithMessage("VKN veya TCKN zorunludur.")
            .Must(TaxNumber.IsValid)
            .WithMessage("Geçersiz VKN (10 hane) veya TCKN (11 hane).");

        RuleFor(x => x.CompanyTitle)
            .NotEmpty().WithMessage("Şirket unvanı zorunludur.")
            .MaximumLength(250);

        RuleFor(x => x.TaxOffice)
            .NotEmpty().WithMessage("Vergi dairesi zorunludur.")
            .MaximumLength(150);

        RuleFor(x => x.Address)
            .NotEmpty().WithMessage("Adres zorunludur.")
            .MaximumLength(500);

        RuleFor(x => x.District)
            .NotEmpty().WithMessage("İlçe zorunludur.")
            .MaximumLength(100);

        RuleFor(x => x.City)
            .NotEmpty().WithMessage("İl zorunludur.")
            .MaximumLength(100);

        When(x => (x.TaxNumber?.Trim().Length ?? 0) == 11, () =>
        {
            RuleFor(x => x.FirstName)
                .NotEmpty().WithMessage("TCKN (şahıs şirketi) için Ad zorunludur.")
                .MaximumLength(100);

            RuleFor(x => x.LastName)
                .NotEmpty().WithMessage("TCKN (şahıs şirketi) için Soyad zorunludur.")
                .MaximumLength(100);
        });

        RuleFor(x => x.AdminFullName)
            .NotEmpty().WithMessage("Yönetici ad soyad zorunludur.")
            .MaximumLength(150);

        RuleFor(x => x.AdminEmail)
            .NotEmpty().WithMessage("E-posta zorunludur.")
            .EmailAddress().WithMessage("Geçerli bir e-posta adresi giriniz.")
            .MaximumLength(150);

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Şifre zorunludur.")
            .MinimumLength(8).WithMessage("Şifre en az 8 karakter olmalıdır.")
            .Matches("[A-Z]").WithMessage("Şifre en az bir büyük harf içermelidir.")
            .Matches("[a-z]").WithMessage("Şifre en az bir küçük harf içermelidir.")
            .Matches("[0-9]").WithMessage("Şifre en az bir rakam içermelidir.");
    }
}

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public sealed class RefreshTokenRequestValidator : AbstractValidator<RefreshTokenRequest>
{
    public RefreshTokenRequestValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty();
    }
}
