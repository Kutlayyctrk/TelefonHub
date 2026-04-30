using TT.Application.DTOs.Customer;
using TT.Application.DTOs.Device;
using TT.Application.DTOs.Sale;

namespace TT.Application.Services
{
    public interface ISaleService
    {
        Task<SaleCreateViewModel> GetCreateViewModelAsync();
        Task<IEnumerable<CustomerReadDto>> SearchCustomersAsync(string query);
        Task<SaleCartResult> ProcessCartSaleAsync(CartSaleRequestDto request);
        Task<List<SalesHistoryItemDto>> GetSalesHistoryAsync(DateTime startDate, DateTime endDate);
        Task<List<SalesHistoryItemDto>> GetCancelledSalesHistoryAsync(DateTime startDate, DateTime endDate);
        Task<List<SalesHistoryItemDto>> SearchSalesHistoryAsync(string query);
        Task<SaleDetailViewModel?> GetSaleDetailAsync(int saleId);
        Task<DeviceReadDto?> GetDeviceSaleDetailAsync(int id);
        Task UndoDeviceSaleAsync(int deviceId);
        Task UndoSaleAsync(int saleId, string cancellationReason);
        Task RevertSaleCancellationAsync(int saleId);
        Task RequestCancellationAsync(int saleId, string reason);
        Task ApproveCancellationAsync(int saleId);
        Task RejectCancellationAsync(int saleId);
        Task UpdateDeviceSaleAsync(int deviceId, decimal salePrice, string? buyerName, string? buyerPhone,
            string? imei = null, string? condition = null, string? storage = null,
            int? batteryPercentage = null, bool? hasBox = null, bool? hasInvoice = null);
        Task UpdateSaleAsync(SaleEditDto dto);
        Task<SaleEditCartViewModel> GetEditCartViewModelAsync(int saleId);
    }
}
