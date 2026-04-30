using FluentValidation;
using TT.UI.Models;

namespace TT.UI.Validators
{
    public class ProfileViewModelValidator : AbstractValidator<ProfileViewModel>
    {
        public ProfileViewModelValidator()
        {
            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("E-posta zorunludur.")
                .EmailAddress().WithMessage("Geçerli bir e-posta adresi giriniz.");

            RuleFor(x => x.CurrentPassword)
                .NotEmpty().WithMessage("Mevcut þifre zorunludur.")
                .When(x => !string.IsNullOrEmpty(x.NewPassword));

            RuleFor(x => x.NewPassword)
                .MinimumLength(6).WithMessage("Yeni þifre en az 6 karakter olmalýdýr.")
                .When(x => !string.IsNullOrEmpty(x.NewPassword));

            RuleFor(x => x.ConfirmNewPassword)
                .NotEmpty().WithMessage("Þifre tekrarý zorunludur.")
                .Equal(x => x.NewPassword).WithMessage("Þifreler eþleþmiyor.")
                .When(x => !string.IsNullOrEmpty(x.NewPassword));
        }
    }
}
