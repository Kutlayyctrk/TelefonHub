using FluentValidation;
using TT.Application.DTOs.DeviceBrand;

namespace TT.Validator.Validations.DeviceBrand
{
    public class DeviceBrandUpdateDtoValidator : AbstractValidator<DeviceBrandUpdateDto>
    {
        public DeviceBrandUpdateDtoValidator()
        {
            RuleFor(x => x.Id)
                .GreaterThan(0).WithMessage("Geçerli bir marka Id'si giriniz.");

            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Marka adı boş olamaz.")
                .MaximumLength(100).WithMessage("Marka adı en fazla 100 karakter olabilir.");
        }
    }
}
