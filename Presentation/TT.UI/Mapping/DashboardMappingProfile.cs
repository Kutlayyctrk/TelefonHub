using AutoMapper;
using TT.Application.DTOs.Dashboard;
using TT.Domain.Enums;
using TT.UI.Models;

namespace TT.UI.Mapping
{
    public class DashboardMappingProfile : Profile
    {
        public DashboardMappingProfile()
        {
            // DashboardSummaryDto ? DashboardViewModel
            CreateMap<DashboardSummaryDto, DashboardViewModel>()
                .ForMember(dest => dest.PendingRepairsCount, opt => opt.MapFrom(src => src.ActiveRepairs))
                .ForMember(dest => dest.DailyTarget, opt => opt.Ignore())
                .ForMember(dest => dest.CurrentUserId, opt => opt.Ignore())
                .ForMember(dest => dest.PendingTodoCount, opt => opt.Ignore());

            // DashboardRecentRepairDto ? DashboardRecentRepair
            CreateMap<DashboardRecentRepairDto, DashboardRecentRepair>()
                .ForMember(dest => dest.RepairStatus, opt => opt.MapFrom(src =>
                    !string.IsNullOrEmpty(src.RepairStatus)
                        ? (RepairStatus)Enum.Parse(typeof(RepairStatus), src.RepairStatus)
                        : RepairStatus.Pending));

            // DashboardRecentAccessorySaleDto ? DashboardRecentAccessorySale
            CreateMap<DashboardRecentAccessorySaleDto, DashboardRecentAccessorySale>();
        }
    }
}
