using FluentValidation;
using TT.Application.DTOs.Repair;
using TT.Domain.Enums;

namespace TT.Validator.Validations.Repair
{
    public class RepairUpdateDtoValidator : AbstractValidator<RepairUpdateDto>
    {
        public RepairUpdateDtoValidator()
        {
            RuleFor(x => x.Id)
                .GreaterThan(0).WithMessage("Bu değer 0'dan büyük olmalıdır.");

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

            RuleFor(x => x.TechnicianNotes)
                .MaximumLength(2000).WithMessage("Teknisyen Notları en fazla 2000 karakter olabilir.")
                .When(x => !string.IsNullOrEmpty(x.TechnicianNotes));

            RuleFor(x => x.RepairStatus)
                .IsInEnum().WithMessage("Tamir Durumu geçersiz.");

            RuleFor(x => x.PaymentStatus)
                .IsInEnum().WithMessage("Ödeme Durumu geçersiz.");

            RuleFor(x => x.DeliveryDeadline)
                .NotEmpty().WithMessage("Teslim Süresi boş bırakılamaz.");
        }
    }
}
