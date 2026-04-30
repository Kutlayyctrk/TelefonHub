using FluentValidation;
using TT.Application.DTOs.ApplicationUser;

namespace TT.Validator.Validations.ApplicationUser
{
    public class ApplicationUserUpdateDtoValidator : AbstractValidator<ApplicationUserUpdateDto>
    {
        public ApplicationUserUpdateDtoValidator()
        {
            RuleFor(x => x.Id)
                .GreaterThan(0).WithMessage("Geçerli bir kullanıcı Id'si giriniz.");

            RuleFor(x => x.FullName)
                .NotEmpty().WithMessage("Ad Soyad boş olamaz.")
                .MaximumLength(100).WithMessage("Ad Soyad en fazla 100 karakter olabilir.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("E-posta boş olamaz.")
                .EmailAddress().WithMessage("Geçerli bir e-posta adresi giriniz.");

            RuleFor(x => x.PhoneNumber)
                .NotEmpty().WithMessage("Telefon numarası boş olamaz.")
                .MaximumLength(11).WithMessage("Telefon numarası en fazla 11 karakter olabilir.")
                .Matches(@"^\d+$").WithMessage("Telefon numarası sadece rakam içermelidir.");
        }
    }
}
