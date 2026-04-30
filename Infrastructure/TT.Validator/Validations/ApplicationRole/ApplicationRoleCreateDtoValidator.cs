using FluentValidation;
using TT.Application.DTOs.ApplicationRole;

namespace TT.Validator.Validations.ApplicationRole
{
    public class ApplicationRoleCreateDtoValidator : AbstractValidator<ApplicationRoleCreateDto>
    {
        public ApplicationRoleCreateDtoValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Rol adı boş olamaz.")
                .MaximumLength(50).WithMessage("Rol adı en fazla 50 karakter olabilir.");
        }
    }
}
