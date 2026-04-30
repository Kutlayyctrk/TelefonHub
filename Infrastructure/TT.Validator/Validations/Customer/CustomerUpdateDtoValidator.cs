using FluentValidation;
using TT.Application.DTOs.Customer;

namespace TT.Validator.Validations.Customer
{
    public class CustomerUpdateDtoValidator : AbstractValidator<CustomerUpdateDto>
    {
        public CustomerUpdateDtoValidator()
        {
            RuleFor(x => x.Id)
                .GreaterThan(0).WithMessage("Geçerli bir müşteri Id'si giriniz.");

            RuleFor(x => x.FullName)
                .NotEmpty().WithMessage("Ad Soyad boş olamaz.")
                .MaximumLength(70).WithMessage("Ad Soyad en fazla 70 karakter olabilir.");

            RuleFor(x => x.PhoneNumber)
                .NotEmpty().WithMessage("Telefon numarası boş olamaz.")
                .MaximumLength(11).WithMessage("Telefon numarası en fazla 11 karakter olabilir.")
                .Matches(@"^\d+$").WithMessage("Telefon numarası sadece rakam içermelidir.");

            RuleFor(x => x.Email)
                .EmailAddress().WithMessage("Geçerli bir e-posta adresi giriniz.")
                .MaximumLength(100).WithMessage("E-posta en fazla 100 karakter olabilir.")
                .When(x => !string.IsNullOrEmpty(x.Email));
        }
    }
}
