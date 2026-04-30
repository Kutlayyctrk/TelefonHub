using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Constants;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.UI.Models;

namespace TT.UI.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ISubscriptionService _subscriptionService;
        private readonly ITenantRepository _tenantRepository;
        private readonly IUnitOfWork _unitOfWork;

        public ProfileController(
            UserManager<ApplicationUser> userManager,
            ISubscriptionService subscriptionService,
            ITenantRepository tenantRepository,
            IUnitOfWork unitOfWork)
        {
            _userManager = userManager;
            _subscriptionService = subscriptionService;
            _tenantRepository = tenantRepository;
            _unitOfWork = unitOfWork;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "Kullanıcı Bilgileri";
            ViewData["Breadcrumb"] = "Kullanıcı Bilgileri";

            ApplicationUser? user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction("Login", "Account");

            ProfileViewModel model = new ProfileViewModel
            {
                Email = user.Email!
            };

            await PopulateSubscriptionInfo(model);
            await PopulateBusinessInfo(model);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ProfileViewModel model)
        {
            ViewData["Title"] = "Kullanıcı Bilgileri";
            ViewData["Breadcrumb"] = "Kullanıcı Bilgileri";

            if (!ModelState.IsValid)
            {
                await PopulateSubscriptionInfo(model);
                return View(model);
            }

            ApplicationUser? user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction("Login", "Account");

            // Update email
            if (!string.Equals(user.Email, model.Email, StringComparison.OrdinalIgnoreCase))
            {
                ApplicationUser? existingUser = await _userManager.FindByEmailAsync(model.Email);
                if (existingUser != null && existingUser.Id != user.Id)
                {
                    ModelState.AddModelError("Email", "Bu e-posta adresi zaten kullanılmaktadır.");
                    await PopulateSubscriptionInfo(model);
                    return View(model);
                }

                user.Email = model.Email;
                user.UserName = model.Email;
                user.NormalizedEmail = model.Email.ToUpperInvariant();
                user.NormalizedUserName = model.Email.ToUpperInvariant();

                IdentityResult emailResult = await _userManager.UpdateAsync(user);
                if (!emailResult.Succeeded)
                {
                    foreach (IdentityError error in emailResult.Errors)
                        ModelState.AddModelError("", error.Description);

                    await PopulateSubscriptionInfo(model);
                    return View(model);
                }
            }

            // Update password
            if (!string.IsNullOrEmpty(model.NewPassword))
            {
                IdentityResult passwordResult = await _userManager.ChangePasswordAsync(user, model.CurrentPassword!, model.NewPassword);
                if (!passwordResult.Succeeded)
                {
                    foreach (IdentityError error in passwordResult.Errors)
                    {
                        string message = error.Code switch
                        {
                            "PasswordMismatch" => "Mevcut şifre hatalı.",
                            "PasswordTooShort" => "Yeni şifre çok kısa.",
                            "PasswordRequiresNonAlphanumeric" => "Şifre en az bir özel karakter içermelidir.",
                            "PasswordRequiresDigit" => "Şifre en az bir rakam içermelidir.",
                            "PasswordRequiresUpper" => "Şifre en az bir büyük harf içermelidir.",
                            "PasswordRequiresLower" => "Şifre en az bir küçük harf içermelidir.",
                            _ => error.Description
                        };
                        ModelState.AddModelError("", message);
                    }

                    await PopulateSubscriptionInfo(model);
                    return View(model);
                }
            }

            TempData["Success"] = "Bilgileriniz başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateBusinessInfo(ProfileViewModel model)
        {
            int tenantId = GetCurrentTenantId();
            if (tenantId <= 0 || !IsYonetici())
                return Forbid();

            Tenant? tenant = await _tenantRepository.GetByIdAsync(tenantId);
            if (tenant == null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(model.CompanyName))
            {
                TempData["Error"] = "İşletme adı boş bırakılamaz.";
                return RedirectToAction(nameof(Index));
            }

            tenant.CompanyName = model.CompanyName.Trim();
            tenant.Address = model.CompanyAddress?.Trim() ?? "";

            _tenantRepository.Update(tenant);
            await _unitOfWork.CommitAsync();

            TempData["Success"] = "İşletme bilgileri başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateSubscriptionInfo(ProfileViewModel model)
        {
            string? tenantRoleClaim = User.FindFirst(ClaimConstants.TenantRole)?.Value;
            if (!string.IsNullOrEmpty(tenantRoleClaim) && int.TryParse(tenantRoleClaim, out int roleValue))
            {
                TenantRole userRoles = (TenantRole)roleValue;
                if (userRoles.HasFlag(TenantRole.Yonetici))
                {
                    string? tenantIdClaim = User.FindFirst(ClaimConstants.TenantId)?.Value;
                    if (!string.IsNullOrEmpty(tenantIdClaim) && int.TryParse(tenantIdClaim, out int tenantId) && tenantId > 0)
                    {
                        SubscriptionInfoDto? info = await _subscriptionService.GetSubscriptionInfoAsync(tenantId);
                        if (info != null)
                        {
                            model.PlanName = info.PlanDisplayName;
                            model.SubscriptionEndDate = info.Plan == SubscriptionPlan.Trial
                                ? info.TrialEndDate
                                : info.SubscriptionEndDate;
                        }
                    }
                }
            }
        }

        private async Task PopulateBusinessInfo(ProfileViewModel model)
        {
            if (!IsYonetici())
                return;

            model.IsYonetici = true;
            int tenantId = GetCurrentTenantId();
            if (tenantId <= 0)
                return;

            Tenant? tenant = await _tenantRepository.GetByIdAsync(tenantId);
            if (tenant != null)
            {
                model.CompanyName = tenant.CompanyName;
                model.CompanyAddress = tenant.Address;
            }
        }

        private bool IsYonetici()
        {
            string? tenantRoleClaim = User.FindFirst(ClaimConstants.TenantRole)?.Value;
            if (!string.IsNullOrEmpty(tenantRoleClaim) && int.TryParse(tenantRoleClaim, out int roleValue))
            {
                TenantRole userRoles = (TenantRole)roleValue;
                return userRoles.HasFlag(TenantRole.Yonetici);
            }
            return false;
        }

        private int GetCurrentTenantId()
        {
            string? tenantIdClaim = User.FindFirst(ClaimConstants.TenantId)?.Value;
            if (!string.IsNullOrEmpty(tenantIdClaim) && int.TryParse(tenantIdClaim, out int tenantId))
                return tenantId;
            return 0;
        }
    }
}
