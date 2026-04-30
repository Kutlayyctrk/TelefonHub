using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TT.Application.DTOs.Repair;
using TT.Contract.Repositories;
using TT.Domain.Entities;
using TT.Domain.Enums;

namespace TT.Application.Managers
{
    public interface IRepairManager:IManager<Repair,RepairCreateDto,RepairUpdateDto,RepairDeleteDto,RepairReadDto>
    {
        Task CancelAsync(int repairId, string cancellationReason);
        Task<int> CountByStatusAsync(RepairStatus status);
        Task<List<RepairDeadlineProjection>> GetActiveDeadlineProjectionsAsync();
        Task<IEnumerable<RepairReadDto>> GetCompletedInDateRangeAsync(DateTime startDateUtc, DateTime endDateUtc);
        Task<IEnumerable<RepairReadDto>> GetPaidInDateRangeAsync(DateTime startDateUtc, DateTime endDateUtc);
        Task<IPagedResult<RepairReadDto>> GetSearchPagedAsync(int page, int pageSize, string? filter, string? status = null, string? searchQuery = null);
    }
}
