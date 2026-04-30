namespace TT.Application.DTOs.RepairModels
{
    public class RepairDeadlineDto
    {
        public int Id { get; set; }
        public string? CustomerName { get; set; }
        public string DeliveryDeadline { get; set; } = string.Empty;
        public string RepairStatus { get; set; } = string.Empty;
    }
}
