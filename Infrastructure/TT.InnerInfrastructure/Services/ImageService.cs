using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using SkiaSharp;
using TT.Application.Services;

namespace TT.InnerInfrastructure.Services
{
    public class ImageService : IImageService
    {
        private readonly IWebHostEnvironment _env;
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaxFileSize = 15 * 1024 * 1024; // 15MB

        public ImageService(IWebHostEnvironment env)
        {
            _env = env;
        }

        public async Task<string?> SaveImageAsWebPAsync(int tenantId, IFormFile? file, string folderName, int maxWidth = 1024)
        {
            if (file == null || file.Length == 0) return null;

            if (file.Length > MaxFileSize)
                throw new InvalidOperationException($"Dosya boyutu {MaxFileSize / (1024 * 1024)}MB'dan büyük olamaz.");

            string extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
                throw new InvalidOperationException("Yalnızca .jpg, .jpeg, .png ve .webp dosyaları yüklenebilir.");

            // Magic Bytes Check (Güvenlik için gerçek dosya tipi kontrolü)
            byte[] buffer = new byte[12];
            using (var stream = file.OpenReadStream())
            {
                await stream.ReadAsync(buffer, 0, 12);
            }

            bool isValidMagic = false;
            // JPEG: FF D8 FF
            if (buffer[0] == 0xFF && buffer[1] == 0xD8 && buffer[2] == 0xFF) isValidMagic = true;
            // PNG: 89 50 4E 47 0D 0A 1A 0A
            else if (buffer[0] == 0x89 && buffer[1] == 0x50 && buffer[2] == 0x4E && buffer[3] == 0x47) isValidMagic = true;
            // WEBP: RIFF....WEBP (52 49 46 46 .... 57 45 42 50)
            else if (buffer[0] == 0x52 && buffer[1] == 0x49 && buffer[2] == 0x46 && buffer[3] == 0x46 &&
                     buffer[8] == 0x57 && buffer[9] == 0x45 && buffer[10] == 0x42 && buffer[11] == 0x50) isValidMagic = true;

            if (!isValidMagic)
                throw new InvalidOperationException("Yüklenen dosya geçerli bir resim formatında değil.");

            // Note: SkiaSharp's decode will also fail if image is invalid, which is our 2nd line of defense.
            using var inputStream = file.OpenReadStream();
            using var managedStream = new SKManagedStream(inputStream);
            using var bitmap = SKBitmap.Decode(managedStream);

            if (bitmap == null)
                throw new InvalidOperationException("Dosya içeriği geçerli bir resim dosyası değil.");

            // Resize if necessary
            SKBitmap finalBitmap = bitmap;
            if (bitmap.Width > maxWidth)
            {
                int newHeight = (int)(bitmap.Height * ((float)maxWidth / bitmap.Width));
                finalBitmap = bitmap.Resize(new SKImageInfo(maxWidth, newHeight), SKFilterQuality.Medium);
            }

            try
            {
                using var image = SKImage.FromBitmap(finalBitmap);
                using var data = image.Encode(SKEncodedImageFormat.Webp, 75); // 75 quality is optimal for size/quality balance

                // Tenant isolation: /wwwroot/uploads/{tenantId}/{folderName}/
                string uploadsDir = Path.Combine(_env.WebRootPath, "uploads", tenantId.ToString(), folderName);
                if (!Directory.Exists(uploadsDir))
                    Directory.CreateDirectory(uploadsDir);

                string fileName = $"{Guid.NewGuid()}.webp";
                string filePath = Path.Combine(uploadsDir, fileName);

                using var stream = File.OpenWrite(filePath);
                data.SaveTo(stream);

                return $"/uploads/{tenantId}/{folderName}/{fileName}";
            }
            finally
            {
                if (finalBitmap != bitmap)
                    finalBitmap.Dispose();
            }
        }

        public bool IsValidImageExtension(string fileName)
        {
            string extension = Path.GetExtension(fileName).ToLowerInvariant();
            return AllowedExtensions.Contains(extension);
        }
    }
}
