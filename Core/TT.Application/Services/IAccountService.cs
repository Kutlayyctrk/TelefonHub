using Microsoft.AspNetCore.Identity;

using TT.Application.DTOs.Account;

namespace TT.Application.Services
{
    public interface IAccountService
    {
        Task<RegisterResultDto> RegisterAsync(RegisterDto dto);
        Task<LoginResultDto> LoginAsync(LoginDto dto);
        Task<bool> SignInAsync(string email, string password);
        Task<string> GenerateEmailConfirmationTokenAsync(string userId);
        Task<IdentityResult> ConfirmEmailAsync(string userId, string token);
        Task<string?> GeneratePasswordResetTokenAsync(string emailOrPhone);
        Task<IdentityResult> ResetPasswordAsync(ResetPasswordModel dto);
    }
}
