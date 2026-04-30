using FluentValidation;
using TT.Application.DTOs.PartCategory;

namespace TT.Validator.Validations.PartCategory
{
    public class PartCategoryCreateDtoValidator : AbstractValidator<PartCategoryCreateDto>
    {
        public PartCategoryCreateDtoValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Kategori adı boş olamaz.")
                .MaximumLength(50).WithMessage("Kategori adı en fazla 50 karakter olabilir.");
        }
    }
}
