using FluentValidation;
using TT.Application.DTOs.AccessoryCategory;

namespace TT.Validator.Validations.AccessoryCategory
{
    public class AccessoryCategoryCreateDtoValidator : AbstractValidator<AccessoryCategoryCreateDto>
    {
        public AccessoryCategoryCreateDtoValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Kategori adı boş olamaz.")
                .MaximumLength(50).WithMessage("Kategori adı en fazla 50 karakter olabilir.");
        }
    }
}
