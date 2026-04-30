namespace TT.Application.Services
{
    public interface ISmsService
    {
        Task<bool> SendSmsAsync(string phoneNumber, string message, string sender);
    }
}
