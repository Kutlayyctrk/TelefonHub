using FluentValidation;
using TT.Application.DTOs.PartCategory;

namespace TT.Validator.Validations.PartCategory
{
    public class PartCategoryUpdateDtoValidator : AbstractValidator<PartCategoryUpdateDto>
    {
        public PartCategoryUpdateDtoValidator()
        {
            RuleFor(x => x.Id)
                .GreaterThan(0).WithMessage("Geçerli bir kategori Id'si giriniz.");

            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Kategori adı boş olamaz.")
                .MaximumLength(50).WithMessage("Kategori adı en fazla 50 karakter olabilir.");
        }
    }
}
