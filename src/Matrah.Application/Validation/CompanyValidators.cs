using FluentValidation;
using Matrah.Application.DTOs.Company;

namespace Matrah.Application.Validation;

public sealed class UpdateCompanyProfileRequestValidator : AbstractValidator<UpdateCompanyProfileRequest>
{
    public UpdateCompanyProfileRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(250);
        RuleFor(x => x.TaxOffice).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Address).NotEmpty().MaximumLength(500);
        RuleFor(x => x.District).NotEmpty().MaximumLength(100);
        RuleFor(x => x.City).NotEmpty().MaximumLength(100);

        RuleFor(x => x.MersisNo)
            .Matches(@"^\d{16}$")
            .When(x => !string.IsNullOrWhiteSpace(x.MersisNo))
            .WithMessage("MERSİS numarası 16 rakamdan oluşmalıdır.");

        RuleFor(x => x.Email)
            .EmailAddress()
            .When(x => !string.IsNullOrWhiteSpace(x.Email));

        RuleFor(x => x.Iban)
            .Must(iban =>
            {
                var cleaned = iban!.Replace(" ", string.Empty).Trim().ToUpperInvariant();
                return cleaned.StartsWith("TR", StringComparison.Ordinal) && cleaned.Length == 26;
            })
            .When(x => !string.IsNullOrWhiteSpace(x.Iban))
            .WithMessage("TR IBAN 26 karakter olmalıdır (TR + 24 rakam).");
    }
}
