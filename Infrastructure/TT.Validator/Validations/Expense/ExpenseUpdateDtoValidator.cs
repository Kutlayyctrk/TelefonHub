using FluentValidation;
using TT.Application.DTOs.Expense;
using TT.Domain.Enums;

namespace TT.Validator.Validations.Expense
{
    public class ExpenseUpdateDtoValidator : AbstractValidator<ExpenseUpdateDto>
    {
        public ExpenseUpdateDtoValidator()
        {
            RuleFor(x => x.Id)
                .GreaterThan(0).WithMessage("Bu değer 0'dan büyük olmalıdır.");

            RuleFor(x => x.ExpenseCategory)
                .IsInEnum().WithMessage("Kategori geçersiz.");

            RuleFor(x => x.CustomCategoryName)
                .NotEmpty().WithMessage("Özel Kategori Adı boş bırakılamaz.")
                .MaximumLength(100).WithMessage("Özel Kategori Adı en fazla 100 karakter olabilir.")
                .When(x => x.ExpenseCategory == ExpenseCategory.Other);

            RuleFor(x => x.Amount)
                .GreaterThan(0).WithMessage("Tutar 0'dan büyük olmalıdır.");

            RuleFor(x => x.Description)
                .MaximumLength(500).WithMessage("Açıklama en fazla 500 karakter olabilir.");

            RuleFor(x => x.ExpenseDate)
                .NotEmpty().WithMessage("Gider Tarihi boş bırakılamaz.");

            RuleFor(x => x.Period)
                .IsInEnum().WithMessage("Periyot geçersiz.")
                .Must(p => p != ExpensePeriod.OneTime).WithMessage("Tekrarlayan gider için geçerli bir periyot seçiniz.")
                .When(x => x.IsRecurring);

            RuleFor(x => x.Period)
                .IsInEnum().WithMessage("Periyot geçersiz.")
                .When(x => !x.IsRecurring);
        }
    }
}
