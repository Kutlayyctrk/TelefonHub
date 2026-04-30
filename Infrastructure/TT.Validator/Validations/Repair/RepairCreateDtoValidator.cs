using FluentValidation;
using TT.Application.DTOs.Repair;
using TT.Domain.Enums;

namespace TT.Validator.Validations.Repair
{
    public class RepairCreateDtoValidator : AbstractValidator<RepairCreateDto>
    {
        public RepairCreateDtoValidator()
        {
            RuleFor(x => x.CustomerId)
                .GreaterThan(0).WithMessage("Müşteri seçilmelidir.");

            RuleFor(x => x.RepairType)
                .IsInEnum().WithMessage("Tamir Türü geçersiz.");

            RuleFor(x => x.DeviceBrandId)
                .NotEmpty().WithMessage("Marka seçilmelidir.");

            RuleFor(x => x.DeviceModelId)
                .NotEmpty().WithMessage("Model seçilmelidir.");

            RuleFor(x => x.DeviceColor)
                .MaximumLength(50).WithMessage("Renk en fazla 50 karakter olabilir.")
                .When(x => !string.IsNullOrEmpty(x.DeviceColor));

            RuleFor(x => x.FaultDescription)
                .NotEmpty().WithMessage("Arıza Açıklaması boş bırakılamaz.")
                .MaximumLength(1000).WithMessage("Arıza Açıklaması en fazla 1000 karakter olabilir.");

            RuleFor(x => x.DevicePassword)
                .MaximumLength(50).WithMessage("Cihaz Şifresi en fazla 50 karakter olabilir.")
                .When(x => !string.IsNullOrEmpty(x.DevicePassword));

            RuleFor(x => x.RepairPrice)
                .GreaterThanOrEqualTo(0).WithMessage("Tamir Ücreti 0'dan büyük veya eşit olmalıdır.");

            RuleFor(x => x.FrontPhotoUrl)
                .MaximumLength(500).WithMessage("Bu alan en fazla 500 karakter olabilir.")
                .When(x => !string.IsNullOrEmpty(x.FrontPhotoUrl));

            RuleFor(x => x.BackPhotoUrl)
                .MaximumLength(500).WithMessage("Bu alan en fazla 500 karakter olabilir.")
                .When(x => !string.IsNullOrEmpty(x.BackPhotoUrl));

            RuleFor(x => x.DeliveryDeadline)
                .NotEmpty().WithMessage("Teslim Süresi boş bırakılamaz.");
        }
    }
}
