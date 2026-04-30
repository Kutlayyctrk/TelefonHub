using System.ComponentModel.DataAnnotations;
using TT.Application.DTOs.Common;
using TT.Domain.Enums;

namespace TT.Application.DTOs.Expense
{
    public class ExpenseUpdateDto : BaseDto, IHasId
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Display(Name = "Gider Kategorisi")]
        public ExpenseCategory? ExpenseCategory { get; set; }

        [Display(Name = "Özel Kategori Adı")]
        public string? CustomCategoryName { get; set; }

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Display(Name = "Tutar")]
        public decimal? Amount { get; set; }

        [Display(Name = "Açıklama")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Display(Name = "Gider Tarihi")]
        public DateTime? ExpenseDate { get; set; }

        [Display(Name = "Periyot")]
        public ExpensePeriod Period { get; set; }

        [Display(Name = "Tekrarlayan Gider")]
        public bool IsRecurring { get; set; }
    }
}
