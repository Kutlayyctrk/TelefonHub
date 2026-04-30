using FluentValidation;
using TT.Application.DTOs.ApplicationUser;

namespace TT.Validator.Validations.ApplicationUser
{
    public class ApplicationUserCreateDtoValidator : AbstractValidator<ApplicationUserCreateDto>
    {
        public ApplicationUserCreateDtoValidator()
        {
            RuleFor(x => x.FullName)
                .NotEmpty().WithMessage("Ad Soyad boş olamaz.")
                .MaximumLength(100).WithMessage("Ad Soyad en fazla 100 karakter olabilir.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("E-posta boş olamaz.")
                .EmailAddress().WithMessage("Geçerli bir e-posta adresi giriniz.");

            RuleFor(x => x.UserName)
                .NotEmpty().WithMessage("Kullanıcı adı boş olamaz.")
                .MaximumLength(50).WithMessage("Kullanıcı adı en fazla 50 karakter olabilir.");

            RuleFor(x => x.PhoneNumber)
                .NotEmpty().WithMessage("Telefon numarası boş olamaz.")
                .MaximumLength(11).WithMessage("Telefon numarası en fazla 11 karakter olabilir.")
                .Matches(@"^\d+$").WithMessage("Telefon numarası sadece rakam içermelidir.");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Şifre boş olamaz.")
                .MinimumLength(6).WithMessage("Şifre en az 6 karakter olmalıdır.");
        }
    }
}
