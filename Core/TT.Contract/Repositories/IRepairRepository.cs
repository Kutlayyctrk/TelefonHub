using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TT.Domain.Entities;
using TT.Domain.Enums;

namespace TT.Contract.Repositories
{
    public interface IRepairRepository : IRepository<Repair>
    {
        Task<int> CountByStatusAsync(RepairStatus status);
        Task<List<RepairDeadlineProjection>> GetActiveDeadlinesAsync();
        Task<int> GetMaxTrackingSequenceAsync(int tenantId);
    }
}
