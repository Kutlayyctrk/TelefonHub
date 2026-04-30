using FluentValidation;
using TT.Application.DTOs.RepairItem;

namespace TT.Validator.Validations.RepairItem
{
    public class RepairItemUpdateDtoValidator : AbstractValidator<RepairItemUpdateDto>
    {
        public RepairItemUpdateDtoValidator()
        {
            RuleFor(x => x.Id)
                .GreaterThan(0).WithMessage("Geçerli bir Id giriniz.");

            RuleFor(x => x.Quantity)
                .GreaterThan(0).WithMessage("Miktar en az 1 olmalıdır.");
        }
    }
}
