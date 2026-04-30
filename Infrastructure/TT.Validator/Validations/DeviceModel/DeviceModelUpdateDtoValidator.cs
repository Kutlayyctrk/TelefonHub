using FluentValidation;
using TT.Application.DTOs.DeviceModel;

namespace TT.Validator.Validations.DeviceModel
{
    public class DeviceModelUpdateDtoValidator : AbstractValidator<DeviceModelUpdateDto>
    {
        public DeviceModelUpdateDtoValidator()
        {
            RuleFor(x => x.Id)
                .GreaterThan(0).WithMessage("Bu değer 0'dan büyük olmalıdır.");

            RuleFor(x => x.BrandId)
                .GreaterThan(0).WithMessage("Marka seçilmelidir.");

            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Model Adı boş bırakılamaz.")
                .MaximumLength(100).WithMessage("Model Adı en fazla 100 karakter olabilir.");
        }
    }
}
