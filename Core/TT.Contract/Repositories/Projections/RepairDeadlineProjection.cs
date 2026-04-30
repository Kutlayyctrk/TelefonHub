using TT.Domain.Enums;

namespace TT.Contract.Repositories
{
    public class RepairDeadlineProjection
    {
        public int Id { get; set; }
        public string? CustomerName { get; set; }
        public DateTime DeliveryDeadline { get; set; }
        public RepairStatus RepairStatus { get; set; }
    }
}
