using FluentValidation;
using TT.Application.DTOs.Supplier;

namespace TT.Validator.Validations.Supplier
{
    public class SupplierUpdateDtoValidator : AbstractValidator<SupplierUpdateDto>
    {
        public SupplierUpdateDtoValidator()
        {
            RuleFor(x => x.Id)
                .GreaterThan(0).WithMessage("Bu değer 0'dan büyük olmalıdır.");

            RuleFor(x => x.CompanyName)
                .NotEmpty().WithMessage("Firma Adı boş bırakılamaz.")
                .MaximumLength(200).WithMessage("Firma Adı en fazla 200 karakter olabilir.");

            RuleFor(x => x.ContactPerson)
                .MaximumLength(100).WithMessage("İlgili Kişi en fazla 100 karakter olabilir.");

            RuleFor(x => x.Phone)
                .MaximumLength(20).WithMessage("Telefon en fazla 20 karakter olabilir.");

            RuleFor(x => x.Email)
                .MaximumLength(150).WithMessage("E-posta en fazla 150 karakter olabilir.")
                .EmailAddress().When(x => !string.IsNullOrEmpty(x.Email)).WithMessage("E-posta geçersiz.");

            RuleFor(x => x.Address)
                .MaximumLength(500).WithMessage("Adres en fazla 500 karakter olabilir.");

            RuleFor(x => x.SupplierType)
                .IsInEnum().WithMessage("Tedarikçi Türü geçersiz.");

            RuleFor(x => x)
                .Must(x => !string.IsNullOrWhiteSpace(x.Phone) || !string.IsNullOrWhiteSpace(x.Email))
                .WithMessage("Telefon veya e-posta alanından en az biri doldurulmalıdır.")
                .OverridePropertyName("Phone");

            RuleFor(x => x.Notes)
                .MaximumLength(1000).WithMessage("Notlar en fazla 1000 karakter olabilir.");
        }
    }
}
