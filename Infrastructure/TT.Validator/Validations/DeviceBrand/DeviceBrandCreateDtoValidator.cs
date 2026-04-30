using FluentValidation;
using TT.Application.DTOs.DeviceBrand;

namespace TT.Validator.Validations.DeviceBrand
{
    public class DeviceBrandCreateDtoValidator : AbstractValidator<DeviceBrandCreateDto>
    {
        public DeviceBrandCreateDtoValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Marka adı boş olamaz.")
                .MaximumLength(100).WithMessage("Marka adı en fazla 100 karakter olabilir.");
        }
    }
}
