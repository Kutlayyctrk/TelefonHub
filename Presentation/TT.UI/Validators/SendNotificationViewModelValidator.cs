using FluentValidation;
using TT.UI.Models;

namespace TT.UI.Validators
{
    public class SendNotificationViewModelValidator : AbstractValidator<SendNotificationViewModel>
    {
        public SendNotificationViewModelValidator()
        {
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("Baþlýk zorunludur.")
                .MaximumLength(200).WithMessage("Baþlýk en fazla 200 karakter olabilir.");

            RuleFor(x => x.Message)
                .NotEmpty().WithMessage("Mesaj zorunludur.")
                .MaximumLength(2000).WithMessage("Mesaj en fazla 2000 karakter olabilir.");
        }
    }
}
