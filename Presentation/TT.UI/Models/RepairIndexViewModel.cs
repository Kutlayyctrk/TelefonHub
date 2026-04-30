using TT.Application.DTOs.Repair;
using TT.Application.DTOs.RepairItem;
using TT.Application.DTOs.RepairModels;

namespace TT.UI.Models
{
    public class RepairIndexViewModel
    {
        public int PendingCount { get; set; }
        public int BeingRepairedCount { get; set; }
        public int RepairedCount { get; set; }
        public int DeliveredCount { get; set; }
        public int CancelledCount { get; set; }

        public List<RepairReadDto> Repairs { get; set; } = [];

        /// <summary>RepairId ? list of items used in that repair (for detail modal).</summary>
        public Dictionary<int, List<RepairItemReadDto>> RepairItemsMap { get; set; } = [];

        // Pagination
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
        public bool HasPreviousPage { get; set; }
        public bool HasNextPage { get; set; }

        /// <summary>Active status filter from query string (Waiting, Repaired, Delivered, Cancelled).</summary>
        public string? ActiveStatus { get; set; }

        /// <summary>Search query from query string.</summary>
        public string? SearchQuery { get; set; }
    }
}
