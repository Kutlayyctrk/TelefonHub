namespace TT.Application.DTOs.PromoCode
{
    public class PromoCodeReadDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public decimal DiscountPercent { get; set; }
        public bool IsActive { get; set; }
        public int? MaxUsageCount { get; set; }
        public int CurrentUsageCount { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? ExpiresAt { get; set; }
    }

    public class PromoCodeCreateDto
    {
        public string Code { get; set; }
        public decimal DiscountPercent { get; set; } = 10;
        public int? MaxUsageCount { get; set; }
        public DateTime? ExpiresAt { get; set; }
    }

    public class PromoCodeValidationResultDto
    {
        public bool IsValid { get; set; }
        public decimal DiscountPercent { get; set; }
        public decimal DiscountedPrice { get; set; }
        public string? ErrorMessage { get; set; }
    }
}
