using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TT.Application.Authorization;
using TT.Application.Services;
using TT.Domain.Constants;
using TT.Domain.Enums;
using TT.UI.Models;

namespace TT.UI.Controllers
{
    [Authorize]
    [RequireTenantRole(TenantRole.Yonetici)]
    public class TeamController : Controller
    {
        private readonly ITeamService _teamService;
        private readonly IFeatureAccessService _featureAccessService;

        public TeamController(ITeamService teamService, IFeatureAccessService featureAccessService)
        {
            _teamService = teamService;
            _featureAccessService = featureAccessService;
        }

        private int GetCurrentUserId() =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        private int GetCurrentTenantId() =>
            int.Parse(User.FindFirstValue(ClaimConstants.TenantId)!);

        [HttpGet]
        public async Task<IActionResult> Manage()
        {
            ViewData["Title"] = "Ekip Yönetimi";
            ViewData["Breadcrumb"] = "Ekip Yönetimi";

            int tenantId = GetCurrentTenantId();
            TeamManageDto teamData = await _teamService.GetTeamDataAsync(tenantId);
            TenantFeatureSummaryDto featureSummary = await _featureAccessService.GetFeatureSummaryAsync(tenantId);

            TeamManageViewModel model = new TeamManageViewModel
            {
                Members = teamData.Members.Select(m => new TeamMemberViewModel
                {
                    UserId = m.UserId,
                    FullName = m.FullName,
                    Email = m.Email,
                    TenantRole = m.TenantRole,
                    LastLoginDate = m.LastLoginDate,
                    CreatedDate = m.CreatedDate,
                    StaffNumber = m.StaffNumber,
                    CanMakeDirectSale = m.CanMakeDirectSale
                }).ToList()
            };

            ViewBag.CurrentUserId = GetCurrentUserId();
            ViewBag.FeatureSummary = featureSummary;
            ViewBag.CanAddUser = await _featureAccessService.CanAddUserAsync(tenantId);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddStaff(AddStaffViewModel model)
        {
            if (!ModelState.IsValid || model.SelectedRoles == null || model.SelectedRoles.Count == 0)
            {
                TempData["Error"] = "Lütfen tüm alanları doğru doldurunuz ve en az bir rol seçiniz.";
                return RedirectToAction(nameof(Manage));
            }

            int tenantId = GetCurrentTenantId();
            int currentUserId = GetCurrentUserId();

            TenantRole combinedRoles = TenantRole.None;
            foreach (int roleValue in model.SelectedRoles)
                combinedRoles |= (TenantRole)roleValue;

            AddStaffResultDto result = await _teamService.AddStaffAsync(tenantId, currentUserId, model.FullName, model.Email, model.Password, combinedRoles);

            if (result.Succeeded)
            {
                TempData["Success"] = $"Personel eklendi. Giriş bilgileri: {model.Email} / {model.Password}";
            }
            else
            {
                TempData["Error"] = result.ErrorMessage;
            }

            return RedirectToAction(nameof(Manage));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeRole(ChangeRoleViewModel model)
        {
            if (!ModelState.IsValid || model.SelectedRoles == null || model.SelectedRoles.Count == 0)
            {
                TempData["Error"] = "Geçersiz işlem. En az bir rol seçiniz.";
                return RedirectToAction(nameof(Manage));
            }

            int tenantId = GetCurrentTenantId();
            int currentUserId = GetCurrentUserId();

            TenantRole combinedRoles = TenantRole.None;
            foreach (int roleValue in model.SelectedRoles)
                combinedRoles |= (TenantRole)roleValue;

            ChangeRoleResultDto result = await _teamService.ChangeUserRoleAsync(model.UserId, combinedRoles, tenantId, currentUserId);

            if (result.Succeeded)
            {
                TempData["Success"] = "Kullanıcı rolleri güncellendi.";
            }
            else
            {
                TempData["Error"] = result.ErrorMessage ?? "Rol değiştirilemedi.";
            }

            return RedirectToAction(nameof(Manage));
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveUser(int userId)
        {
            int tenantId = GetCurrentTenantId();
            int currentUserId = GetCurrentUserId();

            bool result = await _teamService.RemoveUserFromTenantAsync(userId, tenantId, currentUserId);

            if (result)
            {
                TempData["Success"] = "Kullanıcı ekipten çıkarıldı.";
            }
            else
            {
                TempData["Error"] = "Kullanıcı çıkarılamadı. Kendinizi çıkaramazsınız ve en az bir Yönetici olmalıdır.";
            }

            return RedirectToAction(nameof(Manage));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleDirectSale(int userId)
        {
            int tenantId = GetCurrentTenantId();
            int currentUserId = GetCurrentUserId();

            ToggleDirectSaleResultDto result = await _teamService.ToggleDirectSaleAsync(userId, tenantId, currentUserId);

            if (result.Succeeded)
            {
                return Json(new { success = true, newValue = result.NewValue });
            }

            return Json(new { success = false, message = result.ErrorMessage });
        }
    }
}
