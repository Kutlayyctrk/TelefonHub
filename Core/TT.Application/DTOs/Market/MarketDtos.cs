namespace TT.Application.DTOs.Market
{
    public class MarketListingCreateDto
    {
        public int DeviceId { get; set; }
        public decimal DealerPrice { get; set; }
        public string? Description { get; set; }
    }

    public class MarketListingReadDto
    {
        public int Id { get; set; }
        public int TenantId { get; set; }
        public string CompanyName { get; set; } = default!;
        public decimal DealerPrice { get; set; }
        public string City { get; set; } = default!;
        public string? District { get; set; }
        public string BrandName { get; set; } = default!;
        public string ModelName { get; set; } = default!;
        public string? Storage { get; set; }
        public string? Color { get; set; }
        public int? BatteryPercentage { get; set; }
        public string? Condition { get; set; }
        public string? Category { get; set; }
        public bool IsSecondHand { get; set; }
        public string? Photo1Url { get; set; }
        public string? Photo2Url { get; set; }
        public string? Origin { get; set; }
        public bool HasWarranty { get; set; }
        public DateTime? WarrantyEndDate { get; set; }
        public string? Description { get; set; }
        public DateTime CreatedDate { get; set; }
        public bool IsSold { get; set; }
        public DateTime? SoldAt { get; set; }
        public int ViewCount { get; set; }
    }

    public class MarketListingDetailDto : MarketListingReadDto
    {
        public string ContactName { get; set; } = default!;
        public string ContactPhone { get; set; } = default!;
        public string? ContactEmail { get; set; }
    }

    public class MarketSearchFilterDto
    {
        public string? City { get; set; }
        public string? District { get; set; }
        public string? BrandName { get; set; }
        public string? ModelName { get; set; }
        public string? Storage { get; set; }
        public string? Color { get; set; }
        public string? Category { get; set; }
        public string? Condition { get; set; }
        public int? MinBatteryPercentage { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public bool? IsSecondHand { get; set; }
        public string? SearchText { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 24;
    }

    public class MarketSearchResultDto
    {
        public List<MarketListingReadDto> Items { get; set; } = [];
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    }

    public class TenantLocationUpdateDto
    {
        public string City { get; set; } = default!;
        public string? District { get; set; }
    }

    public class MyMarketListingDto
    {
        public int Id { get; set; }
        public int DeviceId { get; set; }
        public decimal DealerPrice { get; set; }
        public string BrandName { get; set; } = default!;
        public string ModelName { get; set; } = default!;
        public string? Storage { get; set; }
        public string? Color { get; set; }
        public string? Condition { get; set; }
        public bool IsActive { get; set; }
        public bool IsSold { get; set; }
        public DateTime CreatedDate { get; set; }
        public int ViewCount { get; set; }
    }
}
