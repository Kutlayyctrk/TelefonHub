using FluentValidation;
using TT.Application.DTOs.Device;

namespace TT.Validator.Validations.Device
{
    public class DeviceUpdateDtoValidator : AbstractValidator<DeviceUpdateDto>
    {
        public DeviceUpdateDtoValidator()
        {
            RuleFor(x => x.Id)
                .GreaterThan(0).WithMessage("Geçerli bir cihaz Id'si giriniz.");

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
                .MaximumLength(10).WithMessage("Cihaz durumu en fazla 10 karakter olabilir.");

            RuleFor(x => x.PurchasePrice)
                .GreaterThanOrEqualTo(0).WithMessage("Alış fiyatı negatif olamaz.");

            RuleFor(x => x.SalePrice)
                .GreaterThanOrEqualTo(0).WithMessage("Satış fiyatı negatif olamaz.");
        }
    }
}
