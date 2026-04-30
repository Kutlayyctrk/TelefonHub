using FluentValidation;
using TT.Application.DTOs.RepairItem;

namespace TT.Validator.Validations.RepairItem
{
    public class RepairItemCreateDtoValidator : AbstractValidator<RepairItemCreateDto>
    {
        public RepairItemCreateDtoValidator()
        {
            RuleFor(x => x.RepairId)
                .GreaterThan(0).WithMessage("Geçerli bir tamir kaydı seçiniz.");

            RuleFor(x => x.PartId)
                .GreaterThan(0).WithMessage("Geçerli bir parça seçiniz.");

            RuleFor(x => x.Quantity)
                .GreaterThan(0).WithMessage("Miktar en az 1 olmalıdır.");
        }
    }
}
