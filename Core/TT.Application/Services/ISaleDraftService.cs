using TT.Application.DTOs.Sale;

namespace TT.Application.Services
{
    public interface ISaleDraftService
    {
        /// <summary>
        /// Satýþ Personeli tarafýndan yeni taslak satýþ oluþturur.
        /// </summary>
        Task<SaleDraftReadDto> CreateAsync(SaleDraftCreateDto dto, int createdByUserId, int tenantId);

        /// <summary>
        /// Kiracýya ait tüm "Bekliyor" taslaklarý listeler (Kasiyer görünümü).
        /// </summary>
        Task<List<SaleDraftReadDto>> GetPendingAsync(int tenantId);

        /// <summary>
        /// Tek taslak getirir (sepet öðeleriyle birlikte).
        /// </summary>
        Task<SaleDraftReadDto?> GetByIdAsync(int id, int tenantId);

        /// <summary>
        /// Kasiyer satýþý tamamladýðýnda taslaðý "Tamamlandý" olarak iþaretler.
        /// </summary>
        Task CompleteDraftAsync(int id, int completedByUserId, int tenantId);

        /// <summary>
        /// Taslaðý iptal eder.
        /// </summary>
        Task CancelDraftAsync(int id, int tenantId);

        /// <summary>
        /// Kiracý envanterinde barkod numarasýna göre ürün arar.
        /// </summary>
        Task<BarcodeProductDto> LookupBarcodeAsync(string barcodeNumber, int tenantId);
    }
}
