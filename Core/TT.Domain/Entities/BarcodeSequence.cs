namespace TT.Domain.Entities
{
    /// <summary>
    /// Global barcode sequence table (not tenant-scoped).
    /// Used to generate globally unique barcode numbers across all tenants.
    /// </summary>
    public class BarcodeSequence
    {
        public int Id { get; set; }
        public int LastNumber { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
