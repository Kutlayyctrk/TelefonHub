using FluentValidation;
using TT.Application.DTOs.Accessory;

namespace TT.Validator.Validations.Accessory
{
    public class AccessoryUpdateDtoValidator : AbstractValidator<AccessoryUpdateDto>
    {
        public AccessoryUpdateDtoValidator()
        {
            RuleFor(x => x.Id)
                .GreaterThan(0).WithMessage("Bu değer 0'dan büyük olmalıdır.");

            RuleFor(x => x.CategoryId)
                .GreaterThan(0).WithMessage("Kategori seçilmelidir.");

            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Aksesuar Adı boş bırakılamaz.")
                .MaximumLength(100).WithMessage("Aksesuar Adı en fazla 100 karakter olabilir.");

            RuleFor(x => x.Description)
                .MaximumLength(500).WithMessage("Açıklama en fazla 500 karakter olabilir.")
                .When(x => !string.IsNullOrEmpty(x.Description));

            RuleFor(x => x.StockQuantity)
                .GreaterThanOrEqualTo(0).WithMessage("Stok Miktarı 0'dan büyük veya eşit olmalıdır.");

            RuleFor(x => x.PurchasePrice)
                .GreaterThanOrEqualTo(0).WithMessage("Alış Fiyatı 0'dan büyük veya eşit olmalıdır.");

            RuleFor(x => x.SalePrice)
                .GreaterThanOrEqualTo(0).WithMessage("Satış Fiyatı 0'dan büyük veya eşit olmalıdır.");

            RuleFor(x => x.MinStockLevel)
                .GreaterThanOrEqualTo(-1).WithMessage("Min. Stok Seviyesi geçersiz.");
        }
    }
}
