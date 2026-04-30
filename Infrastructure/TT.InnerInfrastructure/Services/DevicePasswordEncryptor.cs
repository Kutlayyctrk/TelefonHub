using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging;
using TT.Application.Services;

namespace TT.InnerInfrastructure.Services
{
    public class DevicePasswordEncryptor : IDevicePasswordEncryptor
    {
        private const string Purpose = "DevicePassword.Protection.v1";
        private readonly IDataProtector _protector;
        private readonly ILogger<DevicePasswordEncryptor> _logger;

        public DevicePasswordEncryptor(IDataProtectionProvider provider, ILogger<DevicePasswordEncryptor> logger)
        {
            _protector = provider.CreateProtector(Purpose);
            _logger = logger;
        }

        public string? Encrypt(string? plainText)
        {
            if (string.IsNullOrEmpty(plainText))
                return plainText;

            return _protector.Protect(plainText);
        }

        public string? Decrypt(string? cipherText)
        {
            if (string.IsNullOrEmpty(cipherText))
                return cipherText;

            try
            {
                return _protector.Unprotect(cipherText);
            }
            catch (Exception ex)
            {
                // If decryption fails, the value is likely still plain text
                // from before encryption was implemented.
                _logger.LogWarning(ex, "DevicePassword decryption failed — returning raw value (likely legacy plain text).");
                return cipherText;
            }
        }
    }
}
