using FluentValidation;
using TT.UI.Models;

namespace TT.UI.Validators
{
    public class RegisterViewModelValidator : AbstractValidator<RegisterViewModel>
    {
        public RegisterViewModelValidator()
        {
            RuleFor(x => x.CompanyName)
                .NotEmpty().WithMessage("Firma adı zorunludur.");

            RuleFor(x => x.FullName)
                .NotEmpty().WithMessage("Ad Soyad zorunludur.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("E-posta zorunludur.")
                .EmailAddress().WithMessage("Geçerli bir e-posta giriniz.");

            RuleFor(x => x.Phone)
                .NotEmpty().WithMessage("Telefon zorunludur.");

            RuleFor(x => x.Address)
                .NotEmpty().WithMessage("Adres zorunludur.");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Şifre zorunludur.")
                .MinimumLength(6).WithMessage("Şifre en az 6 karakter olmalıdır.");

            RuleFor(x => x.ConfirmPassword)
                .NotEmpty().WithMessage("Şifre tekrarı zorunludur.")
                .Equal(x => x.Password).WithMessage("Şifreler eşleşmiyor.");

            RuleFor(x => x.AcceptTerms)
                .Equal(true).WithMessage("Gizlilik ve kullanıcı politikası onaylanmalıdır.");
        }
    }
}
