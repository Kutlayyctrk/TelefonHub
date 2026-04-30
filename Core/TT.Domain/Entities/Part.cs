using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TT.Domain.Entities.Common;

namespace TT.Domain.Entities
{
    public class Part:BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public int CategoryId { get; set; } 
        public string Name { get; set; }
        public int StockQuantity { get; set; }
        public decimal PurchasePrice { get; set; }
        public decimal SalePrice { get; set; }
        public int MinStockLevel { get; set; }

        // Barcode
        public string? BarcodeNumber { get; set; }

        // Concurrency Token
        [Timestamp]
        public byte[] RowVersion { get; set; } = null!;

        // Navigation Properties
        public virtual Tenant Tenant { get; set; }
        public virtual PartCategory Category { get; set; } 
        public virtual ICollection<RepairItem> RepairItems { get; set; }
    }
}
