using TT.Application.DTOs.Repair;
using TT.Application.DTOs.RepairItem;

namespace TT.Application.DTOs.RepairModels
{
    public class RepairIndexModel
    {
        public int PendingCount { get; set; }
        public int BeingRepairedCount { get; set; }
        public int RepairedCount { get; set; }
        public int DeliveredCount { get; set; }
        public int CancelledCount { get; set; }
        public List<RepairReadDto> Repairs { get; set; } = [];
        public Dictionary<int, List<RepairItemReadDto>> RepairItemsMap { get; set; } = [];
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
        public bool HasPreviousPage { get; set; }
        public bool HasNextPage { get; set; }
    }
}
