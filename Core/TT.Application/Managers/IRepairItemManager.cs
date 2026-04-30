using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TT.Application.DTOs.RepairItem;
using TT.Domain.Entities;

namespace TT.Application.Managers
{
    public interface IRepairItemManager : IManager<RepairItem, RepairItemCreateDto, RepairItemUpdateDto, RepairItemDeleteDto, RepairItemReadDto>
    {
        Task<List<RepairItemReadDto>> GetByRepairIdsAsync(List<int> repairIds);
        Task<int> GetCurrentMonthUsedPartCountAsync();
    }
}
