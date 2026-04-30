using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TT.Application.Services;
using TT.Domain.Constants;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Domain.Exceptions;
using TT.Domain.Helpers;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Services
{
    public class TeamService : ITeamService
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly IFeatureAccessService _featureAccess;
        private readonly IStaffNumberService _staffNumberService;
        private readonly ILogger<TeamService> _logger;

        public TeamService(
            AppDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<ApplicationRole> roleManager,
            IFeatureAccessService featureAccess,
            IStaffNumberService staffNumberService,
            ILogger<TeamService> logger)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
            _featureAccess = featureAccess;
            _staffNumberService = staffNumberService;
            _logger = logger;
        }

        public async Task<TeamManageDto> GetTeamDataAsync(int tenantId)
        {
            List<TeamMemberDto> members = await _context.Users
                .Where(u => u.TenantId == tenantId && u.Status != DataStatus.Passive)
                .Select(u => new TeamMemberDto
                {
                    UserId = u.Id,
                    FullName = u.FullName,
                    Email = u.Email!,
                    TenantRole = u.TenantRole,
                    LastLoginDate = u.LastLoginDate,
                    CreatedDate = u.CreatedDate,
                    StaffNumber = _context.StaffNumbers
                        .Where(sn => sn.StaffId == u.Id && sn.TenantId == tenantId)
                        .Select(sn => sn.Number)
                        .FirstOrDefault(),
                    CanMakeDirectSale = u.CanMakeDirectSale
                })
                .OrderBy(u => u.TenantRole)
                .ThenBy(u => u.FullName)
                .ToListAsync();

            return new TeamManageDto { Members = members };
        }

        public async Task<AddStaffResultDto> AddStaffAsync(int tenantId, int createdByUserId, string fullName, string email, string password, TenantRole roles)
        {
            // Check subscription limit
            if (!await _featureAccess.CanAddUserAsync(tenantId))
            {
                return new AddStaffResultDto
                {
                    Succeeded = false,
                    ErrorMessage = "Mevcut paketinizdeki kullan\u0131c\u0131 say\u0131s\u0131na ula\u015ft\u0131n\u0131z. Paketinizi y\u00fckseltmeyi deneyebilirsiniz."
                };
            }

            // Validate role combination
            if (!RoleValidationHelper.IsValid(roles, out string roleError))
            {
                return new AddStaffResultDto
                {
                    Succeeded = false,
                    ErrorMessage = roleError
                };
            }

            // Check sales personnel limit if the new user has SatisPersoneli role
            if ((roles & TenantRole.SatisPersoneli) == TenantRole.SatisPersoneli)
            {
                if (!await _featureAccess.CanAddSalesPersonnelAsync(tenantId))
                {
                    return new AddStaffResultDto
                    {
                        Succeeded = false,
                        ErrorMessage = "Mevcut paketinizdeki sat\u0131\u015f personeli say\u0131s\u0131na ula\u015ft\u0131n\u0131z. Paketinizi y\u00fckseltmeyi deneyebilirsiniz."
                    };
                }
            }

            // Check if email already exists in system
            ApplicationUser? existingUser = await _userManager.FindByEmailAsync(email);
            if (existingUser != null)
            {
                return new AddStaffResultDto
                {
                    Succeeded = false,
                    ErrorMessage = "Bu e-posta adresi zaten kay\u0131tl\u0131."
                };
            }

            ApplicationUser user = new ApplicationUser
            {
                FullName = fullName,
                Email = email,
                UserName = email,
                TenantId = tenantId,
                TenantRole = roles,
                CreatedByUserId = createdByUserId,
                EmailConfirmed = true,
                CreatedDate = DateTime.UtcNow,
                Status = DataStatus.Inserted
            };

            IdentityResult identityResult = await _userManager.CreateAsync(user, password);

            if (!identityResult.Succeeded)
            {
                string errors = string.Join(" ", identityResult.Errors.Select(e => e.Description));
                return new AddStaffResultDto
                {
                    Succeeded = false,
                    ErrorMessage = errors
                };
            }

            // Assign the Admin role (same as registration flow)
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

            // Auto-generate staff number
            string staffNumber = await _staffNumberService.GenerateStaffNumberAsync(tenantId, user.Id);

            _logger.LogInformation("Staff added: TenantId={TenantId}, Email={Email}, Roles={Roles}, StaffNumber={StaffNumber}, CreatedBy={CreatedBy}",
                tenantId, email, roles, staffNumber, createdByUserId);

            return new AddStaffResultDto { Succeeded = true };
        }

        public async Task<ChangeRoleResultDto> ChangeUserRoleAsync(int userId, TenantRole newRoles, int tenantId, int currentUserId)
        {
            if (userId == currentUserId)
                return new ChangeRoleResultDto { Succeeded = false, ErrorMessage = "Kendi rolünüzü değiştiremezsiniz." };

            // Validate role combination
            if (!RoleValidationHelper.IsValid(newRoles, out string roleError))
                return new ChangeRoleResultDto { Succeeded = false, ErrorMessage = roleError };

            ApplicationUser? user = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId && u.Status != DataStatus.Passive);

            if (user == null)
                return new ChangeRoleResultDto { Succeeded = false, ErrorMessage = "Kullanıcı bulunamadı." };

            TenantRole oldRole = user.TenantRole;

            // Check sales personnel limit if gaining SatisPersoneli role
            bool gainingsSatisPersoneli = (newRoles & TenantRole.SatisPersoneli) == TenantRole.SatisPersoneli
                && (oldRole & TenantRole.SatisPersoneli) != TenantRole.SatisPersoneli;
            if (gainingsSatisPersoneli && !await _featureAccess.CanAddSalesPersonnelAsync(tenantId))
                return new ChangeRoleResultDto { Succeeded = false, ErrorMessage = "Satış personeli limitine ulaştınız." };

            user.TenantRole = newRoles;
            user.UpdatedDate = DateTime.UtcNow;
            user.Status = DataStatus.Updated;

            await _context.SaveChangesAsync();

            _logger.LogInformation("User role changed: UserId={UserId}, OldRole={OldRole}, NewRoles={NewRoles}, ChangedBy={ChangedBy}",
                userId, oldRole, newRoles, currentUserId);

            return new ChangeRoleResultDto { Succeeded = true };
        }

        public async Task<ResetPasswordResultDto> ResetPasswordAsync(int userId, string newPassword, int tenantId, int currentUserId)
        {
            if (userId == currentUserId)
            {
                return new ResetPasswordResultDto
                {
                    Succeeded = false,
                    ErrorMessage = "Kendi şifrenizi bu ekrandan değiştiremezsiniz."
                };
            }

            ApplicationUser? user = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId && u.Status != DataStatus.Passive);

            if (user == null)
            {
                return new ResetPasswordResultDto
                {
                    Succeeded = false,
                    ErrorMessage = "Kullanıcı bulunamadı."
                };
            }

            string token = await _userManager.GeneratePasswordResetTokenAsync(user);
            IdentityResult result = await _userManager.ResetPasswordAsync(user, token, newPassword);

            if (!result.Succeeded)
            {
                string errors = string.Join(" ", result.Errors.Select(e => e.Description));
                return new ResetPasswordResultDto
                {
                    Succeeded = false,
                    ErrorMessage = errors
                };
            }

            _logger.LogInformation("Password reset: UserId={UserId}, ResetBy={ResetBy}", userId, currentUserId);

            return new ResetPasswordResultDto { Succeeded = true };
        }

        public async Task<bool> RemoveUserFromTenantAsync(int userId, int tenantId, int currentUserId)
        {
            if (userId == currentUserId)
                return false;

            ApplicationUser? user = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId && u.Status != DataStatus.Passive);

            if (user == null)
                return false;

            // Check if this is the last Yönetici
            if (user.TenantRole.HasFlag(TenantRole.Yonetici))
            {
                int otherYoneticiCount = await _context.Users
                    .CountAsync(u => u.TenantId == tenantId
                        && u.Id != userId
                        && ((int)u.TenantRole & (int)TenantRole.Yonetici) != 0
                        && u.Status != DataStatus.Passive);

                if (otherYoneticiCount == 0)
                    return false;
            }

            user.Status = DataStatus.Passive;
            user.PassiveDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("User removed from tenant: UserId={UserId}, TenantId={TenantId}, RemovedBy={RemovedBy}",
                userId, tenantId, currentUserId);

            return true;
        }

        public async Task<ToggleDirectSaleResultDto> ToggleDirectSaleAsync(int userId, int tenantId, int currentUserId)
        {
            ApplicationUser? user = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId && u.Status != DataStatus.Passive);

            if (user == null)
                return new ToggleDirectSaleResultDto { Succeeded = false, ErrorMessage = "Kullan\u0131c\u0131 bulunamad\u0131." };

            if (!user.TenantRole.HasFlag(TenantRole.SatisPersoneli))
                return new ToggleDirectSaleResultDto { Succeeded = false, ErrorMessage = "Bu yetki sadece Sat\u0131\u015f Personeli rol\u00fcne sahip kullan\u0131c\u0131lara verilebilir." };

            user.CanMakeDirectSale = !user.CanMakeDirectSale;
            user.UpdatedDate = DateTime.UtcNow;
            user.Status = DataStatus.Updated;

            await _context.SaveChangesAsync();

            _logger.LogInformation("ToggleDirectSale: UserId={UserId}, NewValue={NewValue}, ChangedBy={ChangedBy}",
                userId, user.CanMakeDirectSale, currentUserId);

            return new ToggleDirectSaleResultDto { Succeeded = true, NewValue = user.CanMakeDirectSale };
        }
    }
}
