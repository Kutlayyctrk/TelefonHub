using FluentValidation;
using TT.UI.Models;

namespace TT.UI.Validators
{
    public class AddStaffViewModelValidator : AbstractValidator<AddStaffViewModel>
    {
        public AddStaffViewModelValidator()
        {
            RuleFor(x => x.FullName)
                .NotEmpty().WithMessage("Ad Soyad zorunludur.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("E-posta adresi zorunludur.")
                .EmailAddress().WithMessage("Geçerli bir e-posta adresi giriniz.");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Þifre zorunludur.")
                .MinimumLength(6).WithMessage("Þifre en az 6 karakter olmalýdýr.");

            RuleFor(x => x.SelectedRoles)
                .NotEmpty().WithMessage("En az bir rol seçilmelidir.");
        }
    }

    public class ChangeRoleViewModelValidator : AbstractValidator<ChangeRoleViewModel>
    {
        public ChangeRoleViewModelValidator()
        {
            RuleFor(x => x.SelectedRoles)
                .NotEmpty().WithMessage("En az bir rol seçilmelidir.");
        }
    }

    public class ResetPasswordViewModelValidator : AbstractValidator<ResetPasswordViewModel>
    {
        public ResetPasswordViewModelValidator()
        {
            RuleFor(x => x.NewPassword)
                .NotEmpty().WithMessage("Yeni þifre zorunludur.")
                .MinimumLength(6).WithMessage("Þifre en az 6 karakter olmalýdýr.");

            RuleFor(x => x.ConfirmPassword)
                .NotEmpty().WithMessage("Þifre tekrarý zorunludur.")
                .Equal(x => x.NewPassword).WithMessage("Þifreler eþleþmiyor.");
        }
    }
}
