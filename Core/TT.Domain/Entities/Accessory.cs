using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TT.Domain.Entities.Common;

namespace TT.Domain.Entities
{
    public class Accessory : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public int CategoryId { get; set; }
        public string Name { get; set; }
        public string? Description { get; set; }
        public int StockQuantity { get; set; }
        public decimal PurchasePrice { get; set; }
        public decimal SalePrice { get; set; }
        public int MinStockLevel { get; set; }
        public int TotalSoldQuantity { get; set; }
        public decimal TotalSoldRevenue { get; set; }
        public DateTime? LastSoldDate { get; set; }

        // Barcode
        public string? BarcodeNumber { get; set; }

        // Concurrency Token
        [Timestamp]
        public byte[] RowVersion { get; set; } = null!; //eþzamanlýlýk kontrolü için RowVersion 

        // Navigation Properties
        public virtual Tenant Tenant { get; set; }
        public virtual AccessoryCategory Category { get; set; }
    }
}
