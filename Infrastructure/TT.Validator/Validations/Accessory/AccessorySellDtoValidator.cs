using FluentValidation;
using TT.Application.DTOs.Accessory;

namespace TT.Validator.Validations.Accessory
{
    public class AccessorySellDtoValidator : AbstractValidator<AccessorySellDto>
    {
        public AccessorySellDtoValidator()
        {
            RuleFor(x => x.AccessoryId)
                .GreaterThan(0).WithMessage("Aksesuar seçilmelidir.");

            RuleFor(x => x.Quantity)
                .GreaterThan(0).WithMessage("Adet 0'dan büyük olmalıdır.");
        }
    }
}
