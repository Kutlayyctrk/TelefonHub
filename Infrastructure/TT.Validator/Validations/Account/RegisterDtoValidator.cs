using FluentValidation;
using TT.Application.DTOs.Account;

namespace TT.Validator.Validations.Account
{
    public class RegisterDtoValidator : AbstractValidator<RegisterDto>
    {
        public RegisterDtoValidator()
        {
            RuleFor(x => x.CompanyName)
                .NotEmpty().WithMessage("Firma adý boþ olamaz.")
                .MaximumLength(100).WithMessage("Firma adý en fazla 100 karakter olabilir.");

            RuleFor(x => x.FullName)
                .NotEmpty().WithMessage("Ad Soyad boþ olamaz.")
                .MaximumLength(100).WithMessage("Ad Soyad en fazla 100 karakter olabilir.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("E-posta boþ olamaz.")
                .EmailAddress().WithMessage("Geçerli bir e-posta adresi giriniz.");

            RuleFor(x => x.Phone)
                .NotEmpty().WithMessage("Telefon numarasý boþ olamaz.")
                .MaximumLength(11).WithMessage("Telefon numarasý en fazla 11 karakter olabilir.")
                .Matches(@"^\d+$").WithMessage("Telefon numarasý sadece rakam içermelidir.");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Þifre boþ olamaz.")
                .MinimumLength(6).WithMessage("Þifre en az 6 karakter olmalýdýr.");

            RuleFor(x => x.Address)
                .NotEmpty().WithMessage("Adres boþ olamaz.")
                .MaximumLength(500).WithMessage("Adres en fazla 500 karakter olabilir.");
        }
    }
}
