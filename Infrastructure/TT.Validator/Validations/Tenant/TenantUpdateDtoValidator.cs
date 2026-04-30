using FluentValidation;
using TT.Application.DTOs.Tenant;

namespace TT.Validator.Validations.Tenant
{
    public class TenantUpdateDtoValidator : AbstractValidator<TenantUpdateDto>
    {
        public TenantUpdateDtoValidator()
        {
            RuleFor(x => x.Id)
                .GreaterThan(0).WithMessage("Geçerli bir Tenant Id'si giriniz.");

            RuleFor(x => x.CompanyName)
                .NotEmpty().WithMessage("Firma adı boş olamaz.")
                .MaximumLength(100).WithMessage("Firma adı en fazla 100 karakter olabilir.");

            RuleFor(x => x.Phone)
                .NotEmpty().WithMessage("Telefon numarası boş olamaz.")
                .MaximumLength(11).WithMessage("Telefon numarası en fazla 11 karakter olabilir.")
                .Matches(@"^\d+$").WithMessage("Telefon numarası sadece rakam içermelidir.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("E-posta boş olamaz.")
                .EmailAddress().WithMessage("Geçerli bir e-posta adresi giriniz.")
                .MaximumLength(100).WithMessage("E-posta en fazla 100 karakter olabilir.");

            RuleFor(x => x.Address)
                .NotEmpty().WithMessage("Adres boş olamaz.");
        }
    }
}
