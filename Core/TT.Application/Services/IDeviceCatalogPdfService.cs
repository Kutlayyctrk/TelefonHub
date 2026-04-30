using TT.Application.DTOs.Device;

namespace TT.Application.Services
{
    public interface IDeviceCatalogPdfService
    {
        byte[] GenerateSingleDevicePdf(DeviceReadDto device, string companyName, string? webRootPath);
        byte[] GenerateCatalogPdf(IEnumerable<DeviceReadDto> devices, string companyName, string? webRootPath);
    }
}
