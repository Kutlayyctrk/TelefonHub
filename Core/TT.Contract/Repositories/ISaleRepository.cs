using TT.Domain.Entities;

namespace TT.Contract.Repositories
{
    public interface ISaleRepository : IRepository<Sale>
    {
        Task<Sale?> GetByIdWithItemsAsync(int id);
        Task<Sale?> GetByIdIncludingCancelledAsync(int id);
        Task<IEnumerable<Sale>> GetSalesInDateRangeAsync(DateTime startDate, DateTime endDate);
        Task<IEnumerable<Sale>> GetCancelledSalesInDateRangeAsync(DateTime startDate, DateTime endDate);
        Task AssignStaffToSaleAsync(int saleId, int staffId);
        Task<(int StaffId, string StaffName)?> GetAssignedStaffAsync(int saleId);
        void RemoveSaleItem(SaleItem saleItem);
        Task<IEnumerable<Sale>> SearchSalesAsync(string query);
    }
}
