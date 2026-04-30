namespace TT.Application.Services
{
    public interface IDevicePasswordEncryptor
    {
        string? Encrypt(string? plainText);
        string? Decrypt(string? cipherText);
    }
}
