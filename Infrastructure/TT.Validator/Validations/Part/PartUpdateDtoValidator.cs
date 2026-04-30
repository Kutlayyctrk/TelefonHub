using FluentValidation;
using TT.Application.DTOs.Part;

namespace TT.Validator.Validations.Part
{
    public class PartUpdateDtoValidator : AbstractValidator<PartUpdateDto>
    {
        public PartUpdateDtoValidator()
        {
            RuleFor(x => x.Id)
                .GreaterThan(0).WithMessage("Bu değer 0'dan büyük olmalıdır.");

            RuleFor(x => x.CategoryId)
                .GreaterThan(0).WithMessage("Kategori seçilmelidir.");

            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Parça Adı boş bırakılamaz.")
                .MaximumLength(100).WithMessage("Parça Adı en fazla 100 karakter olabilir.");

            RuleFor(x => x.StockQuantity)
                .GreaterThanOrEqualTo(0).WithMessage("Stok Miktarı 0'dan büyük veya eşit olmalıdır.");

            RuleFor(x => x.PurchasePrice)
                .GreaterThanOrEqualTo(0).WithMessage("Alış Fiyatı 0'dan büyük veya eşit olmalıdır.");

            RuleFor(x => x.MinStockLevel)
                .GreaterThanOrEqualTo(-1).WithMessage("Min. Stok Seviyesi geçersiz.");
        }
    }
}
