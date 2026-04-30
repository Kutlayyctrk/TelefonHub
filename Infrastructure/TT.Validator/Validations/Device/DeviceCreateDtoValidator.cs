using FluentValidation;
using TT.Application.DTOs.Device;

namespace TT.Validator.Validations.Device
{
    public class DeviceCreateDtoValidator : AbstractValidator<DeviceCreateDto>
    {
        public DeviceCreateDtoValidator()
        {
            RuleFor(x => x.IMEI)
                .NotEmpty().WithMessage("IMEI zorunludur (TR menşeli cihazlar için).")
                .When(x => x.Origin == "TR")
                .DependentRules(() =>
                {
                    RuleFor(x => x.IMEI)
                        .MaximumLength(20).WithMessage("IMEI en fazla 20 karakter olabilir.")
                        .Matches(@"^\d+$").When(x => !string.IsNullOrEmpty(x.IMEI)).WithMessage("IMEI sadece rakam içermelidir.");
                });

            RuleFor(x => x.IMEI)
                .MaximumLength(20).WithMessage("IMEI en fazla 20 karakter olabilir.")
                .Matches(@"^\d+$").When(x => !string.IsNullOrEmpty(x.IMEI)).WithMessage("IMEI sadece rakam içermelidir.")
                .When(x => x.Origin != "TR");

            RuleFor(x => x.Condition)
                .NotEmpty().WithMessage("Cihaz durumu boş olamaz.")
                .MaximumLength(20).WithMessage("Cihaz durumu en fazla 20 karakter olabilir.");

            RuleFor(x => x.PurchasePrice)
                .GreaterThanOrEqualTo(0).WithMessage("Alış fiyatı negatif olamaz.");

            RuleFor(x => x.SalePrice)
                .GreaterThanOrEqualTo(0).WithMessage("Satış fiyatı negatif olamaz.");

            When(x => x.IsSecondHand, () =>
            {
                RuleFor(x => x.BrandId)
                    .NotEmpty().WithMessage("Marka seçilmelidir.");

                RuleFor(x => x.ModelId)
                    .NotEmpty().WithMessage("Model seçilmelidir.");

                RuleFor(x => x.Storage)
                    .NotEmpty().WithMessage("Hafıza seçilmelidir.");

                RuleFor(x => x.BatteryPercentage)
                    .NotNull().WithMessage("Pil sağlığı zorunludur.")
                    .InclusiveBetween(0, 100).WithMessage("Pil sağlığı 0 ile 100 arasında olmalıdır.");

            });
        }
    }
}
