using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using TT.Application.DTOs.Account;
using TT.Application.DTOs.Tenant;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Domain.Constants;
using TT.Domain.Entities;
using TT.Domain.Enums;

namespace TT.InnerInfrastructure.Services
{
    public class AccountService : IAccountService
    {
        private readonly ITenantManager _tenantManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IConfiguration _configuration;
        private readonly ITenantSeedService _tenantSeedService;
        private readonly IStaffNumberService _staffNumberService;

        public AccountService(
            ITenantManager tenantManager,
            UserManager<ApplicationUser> userManager,
            RoleManager<ApplicationRole> roleManager,
            SignInManager<ApplicationUser> signInManager,
            IConfiguration configuration,
            ITenantSeedService tenantSeedService,
            IStaffNumberService staffNumberService)
        {
            _tenantManager = tenantManager;
            _userManager = userManager;
            _roleManager = roleManager;
            _signInManager = signInManager;
            _configuration = configuration;
            _tenantSeedService = tenantSeedService;
            _staffNumberService = staffNumberService;
        }

        public async Task<RegisterResultDto> RegisterAsync(RegisterDto dto)
        {
            // Check if email or phone already exists in Identity Users
            var existingUserByEmail = await _userManager.FindByEmailAsync(dto.Email);
            if (existingUserByEmail != null)
            {
                return new RegisterResultDto { Succeeded = false, Errors = new[] { "Bu e-posta adresi zaten kullanımda." } };
            }

            var usersByPhone = _userManager.Users.Any(u => u.PhoneNumber == dto.Phone);
            if (usersByPhone)
            {
                return new RegisterResultDto { Succeeded = false, Errors = new[] { "Bu telefon numarası zaten kullanımda." } };
            }

            // Check if email or phone already exists in Tenants (SaaS entry)
            // Note: We'll assume the AccountService can access Tenant information through ITenantManager if methods are provided
            // or we can add a check in TenantManager itself.
            
            TenantCreateDto tenantCreateDto = new TenantCreateDto
            {
                CompanyName = dto.CompanyName,
                Phone = dto.Phone,
                Email = dto.Email,
                Address = dto.Address
            };

            TenantReadDto tenantResult = await _tenantManager.CreateAsync(tenantCreateDto);

            await _tenantSeedService.SeedDataForTenantAsync(tenantResult.Id);

            ApplicationUser? user = new ApplicationUser
            {
                FullName = dto.FullName,
                Email = dto.Email,
                UserName = dto.Email,
                PhoneNumber = dto.Phone,
                TenantId = tenantResult.Id,
                TenantRole = TenantRole.Yonetici,
                CreatedDate = DateTime.UtcNow,
                Status = DataStatus.Inserted
            };

            IdentityResult? identityResult = await _userManager.CreateAsync(user, dto.Password);

            if (!identityResult.Succeeded)
            {
                return new RegisterResultDto
                {
                    Succeeded = false,
                    Errors = identityResult.Errors.Select(e => e.Description)
                };
            }

            if (!await _roleManager.RoleExistsAsync(RoleConstants.Admin))
            {
                await _roleManager.CreateAsync(new ApplicationRole
                {
                    Name = RoleConstants.Admin,
                    CreatedDate = DateTime.UtcNow,
                    Status = DataStatus.Inserted
                });
            }

            await _userManager.AddToRoleAsync(user, RoleConstants.Admin);

            // Set OwnerUserId on tenant
            await _tenantManager.SetOwnerUserIdAsync(tenantResult.Id, user.Id);

            // Auto-generate staff number for owner
            await _staffNumberService.GenerateStaffNumberAsync(tenantResult.Id, user.Id);

            return new RegisterResultDto { Succeeded = true };
        }

        public async Task<LoginResultDto> LoginAsync(LoginDto dto)
        {
            ApplicationUser? user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null)
            {
                return new LoginResultDto
                {
                    Succeeded = false,
                    Errors = ["Gecersiz e-posta veya sifre."]
                };
            }
            
            if (!user.EmailConfirmed)
            {
                return new LoginResultDto
                {
                    Succeeded = false,
                    Errors = ["Lütfen önce e-posta adresinizi onaylayınız. Gelen kutunuzu kontrol edin."]
                };
            }

            bool passwordValid = await _userManager.CheckPasswordAsync(user, dto.Password);
            if (!passwordValid)
            {
                return new LoginResultDto
                {
                    Succeeded = false,
                    Errors = ["Gecersiz e-posta veya sifre."]
                };
            }

            IList<string>? roles = await _userManager.GetRolesAsync(user);

            // Reject non-SuperAdmin users that have no tenant assigned
            if (user.TenantId == null && !roles.Contains(RoleConstants.SuperAdmin))
            {
                return new LoginResultDto
                {
                    Succeeded = false,
                    Errors = ["Hesabiniza atanmis bir isletme bulunamadi."]
                };
            }

            List<Claim>? claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Email, user.Email!),
                new(ClaimTypes.Name, user.FullName),
                new(ClaimConstants.TenantId, user.TenantId?.ToString() ?? "0")
            };

            foreach (string role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            IConfigurationSection? jwtSettings = _configuration.GetSection("Jwt");
            SymmetricSecurityKey? key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["Key"]!));
            SigningCredentials? creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            DateTime expiration = DateTime.UtcNow.AddMinutes(double.Parse(jwtSettings["ExpiresInMinutes"]!));

            JwtSecurityToken token = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: claims,
                expires: expiration,
                signingCredentials: creds);

            return new LoginResultDto
            {
                Succeeded = true,
                Token = new JwtSecurityTokenHandler().WriteToken(token),
                Expiration = expiration
            };
        }

        public async Task<bool> SignInAsync(string email, string password)
        {
            ApplicationUser? user = await _userManager.FindByEmailAsync(email);
            if (user == null)
                return false;

            bool passwordValid = await _userManager.CheckPasswordAsync(user, password);
            if (!passwordValid)
                return false;

            await _signInManager.SignInAsync(user, isPersistent: true);
            return true;
        }

        public async Task<string> GenerateEmailConfirmationTokenAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            return await _userManager.GenerateEmailConfirmationTokenAsync(user!);
        }

        public async Task<IdentityResult> ConfirmEmailAsync(string userId, string token)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return IdentityResult.Failed(new IdentityError { Description = "Kullanıcı bulunamadı." });
            return await _userManager.ConfirmEmailAsync(user, token);
        }

        public async Task<string?> GeneratePasswordResetTokenAsync(string emailOrPhone)
        {
            ApplicationUser? user = null;
            if (emailOrPhone.Contains("@"))
            {
                user = await _userManager.FindByEmailAsync(emailOrPhone);
            }
            else
            {
                user = _userManager.Users.FirstOrDefault(u => u.PhoneNumber == emailOrPhone);
            }

            if (user == null) return null;

            return await _userManager.GeneratePasswordResetTokenAsync(user);
        }

        public async Task<IdentityResult> ResetPasswordAsync(ResetPasswordModel dto)
        {
            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null) return IdentityResult.Failed(new IdentityError { Description = "Kullanıcı bulunamadı." });
            return await _userManager.ResetPasswordAsync(user, dto.Token, dto.NewPassword);
        }
    }
}
