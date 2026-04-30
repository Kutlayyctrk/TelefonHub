using Microsoft.AspNetCore.Http;

namespace TT.Application.Services
{
    public interface IImageService
    {
        /// <summary>
        /// Yüklenen resmi WebP formatına dönüştürür, boyutlandırır ve kaydeder.
        /// </summary>
        /// <param name="file">Yüklenen dosya</param>
        /// <param name="tenantId">İlgili kiracı (mağaza) ID'si</param>
        /// <param name="folderName">Kaydedilecek klasör adı (örn: repairs, products)</param>
        /// <param name="maxWidth">Maksimum genişlik (varsayılan 1024px)</param>
        /// <returns>Kaydedilen dosyanın web yolu</returns>
        Task<string?> SaveImageAsWebPAsync(int tenantId, IFormFile? file, string folderName, int maxWidth = 1024);
        
        /// <summary>
        /// Dosya uzantısının izin verilen resim formatlarından biri olup olmadığını kontrol eder.
        /// </summary>
        bool IsValidImageExtension(string fileName);
    }
}
