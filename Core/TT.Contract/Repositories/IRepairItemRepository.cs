using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TT.Domain.Entities;

namespace TT.Contract.Repositories
{
    public interface IRepairItemRepository : IRepository<RepairItem>
    {
        Task<List<RepairItem>> GetByRepairIdsAsync(List<int> repairIds);
    }
}
