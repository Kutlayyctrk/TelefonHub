namespace TT.Application.DTOs.Sale
{
    public class CartAccessoryItem
    {
        public int AccessoryId { get; set; }
        public int Quantity { get; set; }
        public decimal SalePrice { get; set; }
        public bool IsGift { get; set; }
    }
}
