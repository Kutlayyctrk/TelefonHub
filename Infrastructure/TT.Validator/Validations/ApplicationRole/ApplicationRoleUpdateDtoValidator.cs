using FluentValidation;
using TT.Application.DTOs.ApplicationRole;

namespace TT.Validator.Validations.ApplicationRole
{
    public class ApplicationRoleUpdateDtoValidator : AbstractValidator<ApplicationRoleUpdateDto>
    {
        public ApplicationRoleUpdateDtoValidator()
        {
            RuleFor(x => x.Id)
                .GreaterThan(0).WithMessage("Geçerli bir rol Id'si giriniz.");

            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Rol adı boş olamaz.")
                .MaximumLength(50).WithMessage("Rol adı en fazla 50 karakter olabilir.");
        }
    }
}
