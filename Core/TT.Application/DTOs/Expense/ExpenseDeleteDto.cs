using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.Expense
{
    public class ExpenseDeleteDto : BaseDto, IHasId
    {
        public int Id { get; set; }
    }
}
