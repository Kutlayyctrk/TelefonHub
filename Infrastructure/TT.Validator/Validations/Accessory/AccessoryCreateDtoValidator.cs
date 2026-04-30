using FluentValidation;
using TT.Application.DTOs.Accessory;

namespace TT.Validator.Validations.Accessory
{
    public class AccessoryCreateDtoValidator : AbstractValidator<AccessoryCreateDto>
    {
        public AccessoryCreateDtoValidator()
        {
            RuleFor(x => x.CategoryId)
                .GreaterThan(0).WithMessage("Kategori seçilmelidir.");

            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Aksesuar Adý boþ býrakýlamaz.")
                .MaximumLength(100).WithMessage("Aksesuar Adý en fazla 100 karakter olabilir.");

            RuleFor(x => x.Description)
                .MaximumLength(500).WithMessage("Açýklama en fazla 500 karakter olabilir.")
                .When(x => !string.IsNullOrEmpty(x.Description));

            RuleFor(x => x.StockQuantity)
                .GreaterThanOrEqualTo(0).WithMessage("Stok Miktarý 0'dan büyük veya eþit olmalýdýr.");

            RuleFor(x => x.PurchasePrice)
                .GreaterThanOrEqualTo(0).WithMessage("Alýþ Fiyatý 0'dan büyük veya eþit olmalýdýr.");

            RuleFor(x => x.SalePrice)
                .GreaterThanOrEqualTo(0).WithMessage("Satýþ Fiyatý 0'dan büyük veya eþit olmalýdýr.");

            RuleFor(x => x.MinStockLevel)
                .GreaterThanOrEqualTo(-1).WithMessage("Min. Stok Seviyesi geçersiz.");
        }
    }
}
