using FluentValidation;
using TT.Application.DTOs.DeviceModel;

namespace TT.Validator.Validations.DeviceModel
{
    public class DeviceModelCreateDtoValidator : AbstractValidator<DeviceModelCreateDto>
    {
        public DeviceModelCreateDtoValidator()
        {
            RuleFor(x => x.BrandId)
                .GreaterThan(0).WithMessage("Marka seçilmelidir.");

            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Model Adı boş bırakılamaz.")
                .MaximumLength(100).WithMessage("Model Adı en fazla 100 karakter olabilir.");
        }
    }
}
