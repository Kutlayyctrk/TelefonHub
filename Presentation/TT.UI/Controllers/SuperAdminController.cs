using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TT.Application.DTOs.Feedback;
using TT.Application.DTOs.Notification;
using TT.Application.DTOs.PromoCode;
using TT.Application.DTOs.SmsPackage;
using TT.Application.DTOs.SubscriptionRenewal;
using TT.Application.DTOs.Tenant;
using TT.Application.Services;
using TT.Domain.Constants;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Domain.Exceptions;
using TT.Domain.Utilities;
using TT.UI.Models;
using Microsoft.AspNetCore.RateLimiting;

namespace TT.UI.Controllers
{
    [Authorize(Policy = RoleConstants.SuperAdminPolicy)]
    public class SuperAdminController : Controller
    {
        private readonly ISuperAdminService _superAdminService;
        private readonly INotificationService _notificationService;
        private readonly ISubscriptionRenewalService _renewalService;
        private readonly ISmsPackageService _smsPackageService;
        private readonly IFeedbackService _feedbackService;
        private readonly IPromoCodeService _promoCodeService;
        private readonly ITenantOwnerService _tenantOwnerService;
        private readonly ISupportChatService _supportChatService;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ISuperAdminAuditService _auditService;
        private readonly ILogger<SuperAdminController> _logger;

        public SuperAdminController(
            ISuperAdminService superAdminService,
            INotificationService notificationService,
            ISubscriptionRenewalService renewalService,
            ISmsPackageService smsPackageService,
            IFeedbackService feedbackService,
            IPromoCodeService promoCodeService,
            ITenantOwnerService tenantOwnerService,
            ISupportChatService supportChatService,
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            ISuperAdminAuditService auditService,
            ILogger<SuperAdminController> logger)
        {
            _superAdminService = superAdminService;
            _notificationService = notificationService;
            _renewalService = renewalService;
            _smsPackageService = smsPackageService;
            _feedbackService = feedbackService;
            _promoCodeService = promoCodeService;
            _tenantOwnerService = tenantOwnerService;
            _supportChatService = supportChatService;
            _signInManager = signInManager;
            _userManager = userManager;
            _auditService = auditService;
            _logger = logger;
        }

        [AllowAnonymous]
        [HttpGet("Admin/Login")]
        public IActionResult Login()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated && User.IsInRole(RoleConstants.SuperAdmin))
                return RedirectToAction(nameof(SelectDestination));

            return View();
        }

        [AllowAnonymous]
        [HttpPost("Admin/Login")]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("login")]
        public async Task<IActionResult> Login(string email, string password)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                ViewBag.Error = "E-posta ve şifre zorunludur.";
                return View();
            }

            ApplicationUser? user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                _logger.LogWarning("SuperAdmin login: user not found for {Email}", email);
                ViewBag.Error = "Geçersiz e-posta veya şifre.";
                return View();
            }

            if (user.TenantId != null)
            {
                _logger.LogWarning("SuperAdmin login: user {Email} has TenantId={TenantId}, expected null", email, user.TenantId);
                ViewBag.Error = "Geçersiz e-posta veya şifre.";
                return View();
            }

            bool isInRole = await _userManager.IsInRoleAsync(user, RoleConstants.SuperAdmin);
            if (!isInRole)
            {
                _logger.LogWarning("SuperAdmin login: user {Email} is not in SuperAdmin role", email);
                ViewBag.Error = "Bu alana erişim yetkiniz yok.";
                return View();
            }

            _logger.LogInformation("SuperAdmin login: attempting PasswordSignIn for {Email} (EmailConfirmed={EmailConfirmed}, LockoutEnd={LockoutEnd})",
                email, user.EmailConfirmed, user.LockoutEnd);

            Microsoft.AspNetCore.Identity.SignInResult result = await _signInManager.PasswordSignInAsync(user, password, false, lockoutOnFailure: true);

            _logger.LogInformation("SuperAdmin login: PasswordSignIn result — Succeeded={Succeeded}, IsLockedOut={IsLockedOut}, IsNotAllowed={IsNotAllowed}, RequiresTwoFactor={RequiresTwoFactor}",
                result.Succeeded, result.IsLockedOut, result.IsNotAllowed, result.RequiresTwoFactor);

            if (result.Succeeded)
                return RedirectToAction(nameof(SelectDestination));

            if (result.IsLockedOut)
                ViewBag.Error = "Hesap geçici olarak kilitlendi. Lütfen birkaç dakika sonra deneyin.";
            else if (result.IsNotAllowed)
                ViewBag.Error = "Bu hesap ile giriş yapılamıyor. Hesap onayı gerekebilir.";
            else
                ViewBag.Error = "Geçersiz e-posta veya şifre.";

            return View();
        }

        [HttpGet("Admin/SelectDestination")]
        public IActionResult SelectDestination()
        {
            return View();
        }

        [HttpGet("Admin/GetActiveTenants")]
        public async Task<IActionResult> GetActiveTenants(string? search)
        {
            IEnumerable<TenantReadDto> allTenants = await _superAdminService.GetAllTenantsAsync();
            var activeTenants = allTenants
                .Where(t => !t.IsPassive)
                .Where(t => string.IsNullOrEmpty(search) || t.CompanyName.Contains(search, StringComparison.OrdinalIgnoreCase))
                .Select(t => new { t.Id, t.CompanyName, t.Email })
                .OrderBy(t => t.CompanyName)
                .Take(50)
                .ToList();

            return Json(activeTenants);
        }

        [HttpPost("Admin/ImpersonateTenant")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ImpersonateTenant(int tenantId)
        {
            string? userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            ApplicationUser? user = null;
            if (!string.IsNullOrEmpty(userIdStr))
                user = await _userManager.FindByIdAsync(userIdStr);
            if (user == null) return RedirectToAction(nameof(Login));

            IEnumerable<TenantReadDto> allTenants = await _superAdminService.GetAllTenantsAsync();
            TenantReadDto? tenant = allTenants.FirstOrDefault(t => t.Id == tenantId && !t.IsPassive);
            if (tenant == null)
            {
                TempData["Error"] = "Ge\u00e7ersiz veya pasif i\u015fletme.";
                return Redirect("/Admin/SelectDestination");
            }

            // Audit log
            await _auditService.LogImpersonationAsync(
                user.Id, user.Email!, tenantId, tenant.CompanyName,
                HttpContext.Connection.RemoteIpAddress?.ToString());

            // Sign out, refresh security stamp, and re-sign in with impersonation claims
            await _signInManager.SignOutAsync();
            await _userManager.UpdateSecurityStampAsync(user);

            var additionalClaims = new List<Claim>
            {
                new(ClaimConstants.ImpersonatedTenantId, tenantId.ToString()),
                new(ClaimConstants.ImpersonatedCompanyName, tenant.CompanyName),
                new(ClaimConstants.IsImpersonating, "true")
            };

            await _signInManager.SignInWithClaimsAsync(user, isPersistent: false, additionalClaims);

            _logger.LogInformation("SuperAdmin {Email} started impersonating tenant {TenantId} ({TenantName})",
                user.Email, tenantId, tenant.CompanyName);

            return RedirectToAction("Index", "Home");
        }

        [HttpPost("Admin/ExitImpersonation")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ExitImpersonation()
        {
            string? userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            ApplicationUser? user = null;
            if (!string.IsNullOrEmpty(userIdStr))
                user = await _userManager.FindByIdAsync(userIdStr);
            if (user == null) return Redirect("/Admin/Login");

            // Sign out completely, update security stamp, then re-sign in clean
            await _signInManager.SignOutAsync();
            await _userManager.UpdateSecurityStampAsync(user);
            await _signInManager.SignInAsync(user, isPersistent: false);

            _logger.LogInformation("SuperAdmin {Email} exited tenant impersonation", user.Email);

            return Redirect("/Admin/SelectDestination");
        }

        [HttpGet("Admin/Dashboard")]
        public async Task<IActionResult> Dashboard()
        {
            SuperAdminDashboardDto model = await _superAdminService.GetDashboardAsync();
            model.UnreadSupportChats = await _supportChatService.GetUnreadCountForAdminAsync();
            return View(model);
        }

        [HttpGet("Admin/Dashboard/GrowthData")]
        public async Task<IActionResult> GrowthData([FromQuery] string period = "monthly")
        {
            TenantGrowthChartDto data = await _superAdminService.GetTenantGrowthDataAsync(period);
            return Json(data);
        }

        [HttpGet("Admin/Tenants")]
        public async Task<IActionResult> Tenants()
        {
            IEnumerable<TenantReadDto> tenants = await _superAdminService.GetAllTenantsAsync();
            return View(tenants);
        }

        [HttpGet("Admin/Tenants/Details/{id}")]
        public async Task<IActionResult> TenantDetails(int id)
        {
            SuperAdminTenantDetailsDto? details = await _superAdminService.GetTenantDetailsAsync(id);
            if (details == null)
                return NotFound();

            return View(details);
        }

        [HttpPost("Admin/Tenants/UpdateSubscriptionEndDate")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateSubscriptionEndDate(int tenantId, string subscriptionEndDate)
        {
            if (!DateTime.TryParse(subscriptionEndDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedDate))
            {
                TempData["Error"] = "Geçersiz tarih formatı.";
                return RedirectToAction(nameof(TenantDetails), new { id = tenantId });
            }

            await _superAdminService.UpdateSubscriptionEndDateAsync(tenantId, parsedDate);
            TempData["Success"] = "Abonelik bitiş tarihi güncellendi.";
            return RedirectToAction(nameof(TenantDetails), new { id = tenantId });
        }

        [HttpPost("Admin/Tenants/AssignSmsPackage")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignSmsPackage(int tenantId, string smsEndDate)
        {
            if (!DateTime.TryParse(smsEndDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedDate))
            {
                TempData["Error"] = "Geçersiz tarih formatı.";
                return RedirectToAction(nameof(TenantDetails), new { id = tenantId });
            }

            await _superAdminService.AssignSmsPackageAsync(tenantId, parsedDate);

            ApplicationUser? user = await _userManager.GetUserAsync(User);
            await _notificationService.CreateNotificationAsync(new NotificationCreateDto
            {
                Title = "SMS Paketiniz Aktifle\u015ftirildi!",
                Message = $"SMS paketi aboneli\u011finiz y\u00f6neticiniz taraf\u0131ndan aktifle\u015ftirilmi\u015ftir. SMS \u00f6zelli\u011finden yararlanmaya ba\u015flayabilirsiniz.",
                Type = NotificationType.Success,
                TargetType = NotificationTargetType.SpecificTenant,
                TargetTenantId = tenantId
            }, user!.Id);

            TempData["Success"] = $"SMS paketi ba\u015far\u0131yla tan\u0131mland\u0131. Biti\u015f: {parsedDate:dd.MM.yyyy}";
            return RedirectToAction(nameof(TenantDetails), new { id = tenantId });
        }

        [HttpPost("Admin/Tenants/AssignManualSubscription")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignManualSubscription(int tenantId, string plan, string billingPeriod, string endDate)
        {
            if (!DateTime.TryParse(endDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedEndDate))
            {
                TempData["Error"] = "Geçersiz tarih formatı.";
                return RedirectToAction(nameof(TenantDetails), new { id = tenantId });
            }

            if (!Enum.TryParse<SubscriptionPlan>(plan, out SubscriptionPlan parsedPlan) || parsedPlan == SubscriptionPlan.Trial)
            {
                TempData["Error"] = "Geçersiz plan seçimi.";
                return RedirectToAction(nameof(TenantDetails), new { id = tenantId });
            }

            BillingPeriod parsedBilling = billingPeriod == "Annual" ? BillingPeriod.Annual : BillingPeriod.Monthly;

            await _superAdminService.AssignManualSubscriptionAsync(tenantId, parsedPlan, parsedBilling, parsedEndDate);

            ApplicationUser? user = await _userManager.GetUserAsync(User);
            await _notificationService.CreateNotificationAsync(new NotificationCreateDto
            {
                Title = "Aboneliğiniz Aktifleştirildi!",
                Message = $"'{parsedPlan}' planı aboneliğiniz yöneticiniz tarafından aktifleştirilmiştir. Tüm özelliklerden yararlanmaya başlayabilirsiniz.",
                Type = NotificationType.Success,
                TargetType = NotificationTargetType.SpecificTenant,
                TargetTenantId = tenantId
            }, user!.Id);

            TempData["Success"] = $"Manuel abonelik başarıyla tanımlandı. Plan: {parsedPlan}, Bitiş: {parsedEndDate:dd.MM.yyyy}";
            return RedirectToAction(nameof(TenantDetails), new { id = tenantId });
        }

        [HttpPost("Admin/Tenants/UpdateTrialEndDate")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateTrialEndDate(int tenantId, string trialEndDate)
        {
            if (!DateTime.TryParse(trialEndDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedDate))
            {
                TempData["Error"] = "Geçersiz tarih formatı.";
                return RedirectToAction(nameof(TenantDetails), new { id = tenantId });
            }

            await _superAdminService.UpdateTrialEndDateAsync(tenantId, parsedDate);
            TempData["Success"] = "Deneme süresi bitiş tarihi güncellendi.";
            return RedirectToAction(nameof(TenantDetails), new { id = tenantId });
        }

        [HttpPost("Admin/Tenants/Suspend")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Suspend(int tenantId)
        {
            await _superAdminService.SuspendTenantAsync(tenantId);
            TempData["Success"] = "Kiracı askıya alındı.";
            return RedirectToAction(nameof(Tenants));
        }

        [HttpPost("Admin/Tenants/Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int tenantId)
        {
            await _superAdminService.DeleteTenantAsync(tenantId);
            TempData["Success"] = "Kiracı ve tüm verileri kalıcı olarak silindi.";
            return RedirectToAction(nameof(Tenants));
        }

        [HttpPost("Admin/Tenants/Activate")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Activate(int tenantId)
        {
            await _superAdminService.ActivateTenantAsync(tenantId);
            TempData["Success"] = "Kiracı aktifleştirildi.";
            return RedirectToAction(nameof(TenantDetails), new { id = tenantId });
        }

        [HttpGet("Admin/Subscriptions")]
        public async Task<IActionResult> Subscriptions()
        {
            IEnumerable<TenantReadDto> tenants = await _superAdminService.GetAllTenantsAsync();
            return View(tenants);
        }




        [HttpGet("Admin/Complaints")]
        public async Task<IActionResult> Complaints(FeedbackType? type, FeedbackStatus? status)
        {
            FeedbackDashboardDto dashboard = await _feedbackService.GetDashboardAsync(type, status);
            ViewData["ActiveMenu"] = "Complaints";
            ViewData["Breadcrumb"] = "Şikayet ve Öneriler";
            ViewBag.TypeFilter = type;
            ViewBag.StatusFilter = status;
            return View(dashboard);
        }

        [HttpPost("Admin/Complaints/MarkAsRead")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkFeedbackAsRead(int feedbackId)
        {
            await _feedbackService.MarkAsReadAsync(feedbackId);
            TempData["Success"] = "Geri bildirim okundu olarak işaretlendi.";
            return Redirect("/Admin/Complaints");
        }

        [HttpGet("Admin/Settings")]
        public async Task<IActionResult> Settings()
        {
            var plans = await _superAdminService.GetPlanSettingsAsync();
            return View(plans);
        }

        [HttpPost("Admin/Settings/UpdateSubscription")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateSubscription(SubscriptionPlan planType, decimal monthlyPrice, decimal yearlyPrice, int trialDays)
        {
            try
            {
                await _superAdminService.UpdatePlanSettingsAsync(planType, monthlyPrice, yearlyPrice, trialDays);
                return Json(new { success = true, message = "Plan ayarları güncellendi." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Plan güncelleme hatası: {PlanType}", planType);
                return Json(new { success = false, message = "Bir hata oluştu: " + ex.Message });
            }
        }

        // ?? Notifications ??????????????????????????????????????

        [HttpGet("Admin/Notifications")]
        public async Task<IActionResult> Notifications()
        {
            List<NotificationReadDto> notifications = await _notificationService.GetAllNotificationsAsync();
            IEnumerable<TenantReadDto> tenants = await _superAdminService.GetAllTenantsAsync();
            ViewBag.Tenants = tenants;
            ViewData["ActiveMenu"] = "Notifications";
            ViewData["Breadcrumb"] = "Bildirimler";
            return View(notifications);
        }

        [HttpPost("Admin/Notifications/Send")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendNotification(SendNotificationViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = string.Join(" ", ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage));
                return Redirect("/Admin/Notifications");
            }

            ApplicationUser? user = await _userManager.GetUserAsync(User);
            await _notificationService.CreateNotificationAsync(new NotificationCreateDto
            {
                Title = model.Title,
                Message = model.Message,
                Type = model.Type,
                TargetType = model.TargetType,
                TargetTenantId = model.TargetTenantId
            }, user!.Id);

            TempData["Success"] = "Bildirim başarıyla gönderildi.";
            return Redirect("/Admin/Notifications");
        }

        [HttpPost("Admin/Notifications/Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteNotification(int notificationId)
        {
            await _notificationService.DeleteNotificationAsync(notificationId);
            TempData["Success"] = "Bildirim silindi.";
            return Redirect("/Admin/Notifications");
        }

        // ?? Subscription Requests ??????????????????????????????

        [HttpGet("Admin/SubscriptionRequests")]
        public async Task<IActionResult> SubscriptionRequests()
        {
            RenewalRequestsDashboardDto dashboard = await _renewalService.GetDashboardAsync();
            ViewData["ActiveMenu"] = "SubscriptionRequests";
            ViewData["Breadcrumb"] = "Abonelik Talepleri";
            return View(dashboard);
        }

        [HttpGet("Admin/SubscriptionRequests/Details/{id}")]
        public async Task<IActionResult> SubscriptionRequestDetails(int id)
        {
            RenewalRequestReadDto? detail = await _renewalService.GetRequestDetailsAsync(id);
            if (detail == null) return NotFound();
            ViewData["ActiveMenu"] = "SubscriptionRequests";
            ViewData["Breadcrumb"] = "Talep Detayı";
            return View(detail);
        }

        [HttpPost("Admin/SubscriptionRequests/Approve")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveRequest(int requestId)
        {
            ApplicationUser? user = await _userManager.GetUserAsync(User);
            await _renewalService.ApproveRequestAsync(requestId, user!.Id);
            TempData["Success"] = "Abonelik talebi onaylandı ve abonelik güncellendi.";
            return Redirect("/Admin/SubscriptionRequests");
        }

        [HttpPost("Admin/SubscriptionRequests/Reject")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectRequest(int requestId, string reason)
        {
            ApplicationUser? user = await _userManager.GetUserAsync(User);
            await _renewalService.RejectRequestAsync(requestId, reason ?? "Belirtilmedi", user!.Id);
            TempData["Success"] = "Abonelik talebi reddedildi.";
            return Redirect("/Admin/SubscriptionRequests");
        }

        // ── SMS Package Requests ────────────────────────────────

        [HttpGet("Admin/SmsPackageRequests")]
        public async Task<IActionResult> SmsPackageRequests()
        {
            SmsPackageRequestsDashboardDto dashboard = await _smsPackageService.GetDashboardAsync();
            ViewData["ActiveMenu"] = "SmsPackageRequests";
            ViewData["Breadcrumb"] = "SMS Paketi Talepleri";
            return View(dashboard);
        }

        [HttpGet("Admin/SmsPackageRequests/Details/{id}")]
        public async Task<IActionResult> SmsPackageRequestDetails(int id)
        {
            SmsPackageRequestReadDto? detail = await _smsPackageService.GetRequestDetailsAsync(id);
            if (detail == null) return NotFound();
            ViewData["ActiveMenu"] = "SmsPackageRequests";
            ViewData["Breadcrumb"] = "SMS Paketi Talep Detayı";
            return View(detail);
        }

        [HttpPost("Admin/SmsPackageRequests/Approve")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveSmsPackageRequest(int requestId)
        {
            ApplicationUser? user = await _userManager.GetUserAsync(User);
            await _smsPackageService.ApproveRequestAsync(requestId, user!.Id);
            TempData["Success"] = "SMS paketi talebi onaylandı ve SMS özelliği aktifleştirildi.";
            return Redirect("/Admin/SmsPackageRequests");
        }

        [HttpPost("Admin/SmsPackageRequests/Reject")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectSmsPackageRequest(int requestId, string reason)
        {
            ApplicationUser? user = await _userManager.GetUserAsync(User);
            await _smsPackageService.RejectRequestAsync(requestId, reason ?? "Belirtilmedi", user!.Id);
            TempData["Success"] = "SMS paketi talebi reddedildi.";
            return Redirect("/Admin/SmsPackageRequests");
        }

        [HttpPost("Admin/SmsPackageRequests/Revoke")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RevokeSmsPackage(int tenantId)
        {
            ApplicationUser? user = await _userManager.GetUserAsync(User);
            await _smsPackageService.RevokeSmsPackageAsync(tenantId, user!.Id);
            TempData["Success"] = "SMS paketi ba\u015far\u0131yla iptal edildi.";
            return Redirect("/Admin/SmsPackageRequests");
        }

        // Promo Codes

        [HttpGet("Admin/PromoCodes")]
        public async Task<IActionResult> PromoCodes()
        {
            IEnumerable<PromoCodeReadDto> codes = await _promoCodeService.GetAllAsync();
            ViewData["ActiveMenu"] = "PromoCodes";
            ViewData["Breadcrumb"] = "Promosyon Kodları";
            return View(codes);
        }

        [HttpPost("Admin/PromoCodes/Create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreatePromoCode(PromoCodeCreateDto model)
        {
            try
            {
                await _promoCodeService.CreateAsync(model);
                TempData["Success"] = "Promosyon kodu başarıyla oluşturuldu.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            return Redirect("/Admin/PromoCodes");
        }

        [HttpPost("Admin/PromoCodes/Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePromoCode(int promoCodeId)
        {
            await _promoCodeService.DeleteAsync(promoCodeId);
            TempData["Success"] = "Promosyon kodu silindi.";
            return Redirect("/Admin/PromoCodes");
        }

        [HttpPost("Admin/Logout")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return Redirect("/Admin/Login");
        }

        // Passive Records

        [HttpGet("Admin/PassiveRecords")]
        public async Task<IActionResult> PassiveRecords()
        {
            PassiveRecordsDashboardDto model = await _superAdminService.GetPassiveRecordsAsync();
            ViewData["ActiveMenu"] = "PassiveRecords";
            ViewData["Breadcrumb"] = "Pasif Veriler";
            return View(model);
        }

        [HttpPost("Admin/PassiveRecords/HardDelete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HardDeletePassiveRecord(string entityType, int id)
        {
            try
            {
                await _superAdminService.HardDeletePassiveRecordAsync(entityType, id);
                TempData["Success"] = "Kayıt kalıcı olarak silindi.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            catch (KeyNotFoundException)
            {
                TempData["Error"] = "Kayıt bulunamadı.";
            }
            return Redirect("/Admin/PassiveRecords");
        }

        // TenantOwner Management

        [HttpGet("Admin/TenantOwners")]
        public async Task<IActionResult> TenantOwners()
        {
            var owners = await _tenantOwnerService.GetAllAsync();
            ViewData["ActiveMenu"] = "TenantOwners";
            ViewData["Breadcrumb"] = "Patron Y\u00f6netimi";
            return View(owners);
        }

        [HttpGet("Admin/TenantOwners/Create")]
        public IActionResult TenantOwnerCreate()
        {
            ViewData["ActiveMenu"] = "TenantOwners";
            ViewData["Breadcrumb"] = "Yeni Patron Olu\u015ftur";
            return View();
        }

        [HttpPost("Admin/TenantOwners/Create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TenantOwnerCreate(string fullName, string phone, string email, string password, string confirmPassword, string subscriptionStartDate, string subscriptionEndDate)
        {
            ViewData["ActiveMenu"] = "TenantOwners";
            ViewData["Breadcrumb"] = "Yeni Patron Olu\u015ftur";

            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(phone)
                || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                TempData["Error"] = "T\u00fcm alanlar zorunludur.";
                return Redirect("/Admin/TenantOwners/Create");
            }

            if (password != confirmPassword)
            {
                TempData["Error"] = "\u015eifreler e\u015fle\u015fmiyor.";
                return Redirect("/Admin/TenantOwners/Create");
            }

            if (!DateTime.TryParse(subscriptionStartDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedStartDate))
            {
                TempData["Error"] = "Ge\u00e7ersiz abonelik ba\u015flang\u0131\u00e7 tarihi.";
                return Redirect("/Admin/TenantOwners/Create");
            }

            if (!DateTime.TryParse(subscriptionEndDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedEndDate))
            {
                TempData["Error"] = "Ge\u00e7ersiz abonelik biti\u015f tarihi.";
                return Redirect("/Admin/TenantOwners/Create");
            }

            // Check email uniqueness
            var existingUser = await _userManager.FindByEmailAsync(email.Trim());
            if (existingUser != null)
            {
                TempData["Error"] = "Bu e-posta adresi zaten kullan\u0131lmaktad\u0131r.";
                return Redirect("/Admin/TenantOwners/Create");
            }

            try
            {
                // Create new ApplicationUser
                var user = new ApplicationUser
                {
                    FullName = fullName.Trim(),
                    Email = email.Trim(),
                    UserName = email.Trim(),
                    PhoneNumber = phone.Trim(),
                    TenantId = null,
                    TenantRole = TenantRole.Yonetici,
                    EmailConfirmed = true,
                    CreatedDate = DateTime.UtcNow,
                    Status = DataStatus.Inserted
                };

                IdentityResult identityResult = await _userManager.CreateAsync(user, password);
                if (!identityResult.Succeeded)
                {
                    string errors = string.Join(" ", identityResult.Errors.Select(e => e.Description));
                    TempData["Error"] = "Kullan\u0131c\u0131 olu\u015fturulamad\u0131: " + errors;
                    return Redirect("/Admin/TenantOwners/Create");
                }

                // Assign Admin role
                if (!await _userManager.IsInRoleAsync(user, RoleConstants.Admin))
                    await _userManager.AddToRoleAsync(user, RoleConstants.Admin);

                // Create TenantOwner record
                int id = await _tenantOwnerService.CreateAsync(user.Id, fullName.Trim(), email.Trim(), parsedStartDate, parsedEndDate);

                TempData["Success"] = "Patron ba\u015far\u0131yla olu\u015fturuldu.";
                return Redirect("/Admin/TenantOwners");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "TenantOwner olu\u015fturulurken hata");
                TempData["Error"] = "Bir hata olu\u015ftu: " + ex.Message;
                return Redirect("/Admin/TenantOwners/Create");
            }
        }

        [HttpGet("Admin/TenantOwners/Edit/{id}")]
        public async Task<IActionResult> TenantOwnerEdit(int id)
        {
            var detail = await _tenantOwnerService.GetDetailAsync(id);
            if (detail == null) return NotFound();

            var unassigned = await _tenantOwnerService.GetUnassignedTenantsAsync();
            ViewBag.UnassignedTenants = unassigned;
            ViewData["ActiveMenu"] = "TenantOwners";
            ViewData["Breadcrumb"] = "Patron Detay\u0131";
            return View(detail);
        }

        [HttpPost("Admin/TenantOwners/Edit")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TenantOwnerEditPost(int id, string fullName, string email)
        {
            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email))
            {
                TempData["Error"] = "Ad ve e-posta zorunludur.";
                return Redirect($"/Admin/TenantOwners/Edit/{id}");
            }

            await _tenantOwnerService.UpdateAsync(id, fullName.Trim(), email.Trim());
            TempData["Success"] = "Patron bilgileri g\u00fcncellendi.";
            return Redirect($"/Admin/TenantOwners/Edit/{id}");
        }

        [HttpPost("Admin/TenantOwners/Deactivate")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TenantOwnerDeactivate(int id)
        {
            await _tenantOwnerService.DeactivateAsync(id);
            TempData["Success"] = "Patron pasife al\u0131nd\u0131.";
            return Redirect("/Admin/TenantOwners");
        }

        [HttpPost("Admin/TenantOwners/Activate")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TenantOwnerActivate(int id)
        {
            await _tenantOwnerService.ActivateAsync(id);
            TempData["Success"] = "Patron aktifle\u015ftirildi.";
            return Redirect($"/Admin/TenantOwners/Edit/{id}");
        }

        [HttpPost("Admin/TenantOwners/Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TenantOwnerDelete(int id)
        {
            try
            {
                await _tenantOwnerService.DeleteAsync(id);
                TempData["Success"] = "Patron kal\u0131c\u0131 olarak silindi.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            return Redirect("/Admin/TenantOwners");
        }

        [HttpPost("Admin/TenantOwners/AssignTenant")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignTenant(int tenantOwnerId, int tenantId)
        {
            try
            {
                await _tenantOwnerService.AssignTenantAsync(tenantOwnerId, tenantId);
                TempData["Success"] = "\u015eube ba\u015far\u0131yla atand\u0131.";
            }
            catch (SubscriptionLimitException ex)
            {
                TempData["Error"] = ex.Message;
            }
            return Redirect($"/Admin/TenantOwners/Edit/{tenantOwnerId}");
        }

        [HttpPost("Admin/TenantOwners/UnassignTenant")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UnassignTenant(int tenantOwnerId, int tenantId)
        {
            await _tenantOwnerService.UnassignTenantAsync(tenantOwnerId, tenantId);
            TempData["Success"] = "\u015eube atamas\u0131 kald\u0131r\u0131ld\u0131.";
            return Redirect($"/Admin/TenantOwners/Edit/{tenantOwnerId}");
        }

        [HttpGet("Admin/Profile")]
        public async Task<IActionResult> Profile()
        {
            ApplicationUser? user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction(nameof(Login));

            ProfileViewModel model = new ProfileViewModel
            {
                Email = user.Email!
            };

            ViewData["ActiveMenu"] = "Profile";
            ViewData["Breadcrumb"] = "Hesap Bilgileri";
            return View(model);
        }

        [HttpPost("Admin/Profile")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(ProfileViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewData["ActiveMenu"] = "Profile";
                ViewData["Breadcrumb"] = "Hesap Bilgileri";
                return View(model);
            }

            ApplicationUser? user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction(nameof(Login));

            // Update email
            if (!string.Equals(user.Email, model.Email, StringComparison.OrdinalIgnoreCase))
            {
                ApplicationUser? existingUser = await _userManager.FindByEmailAsync(model.Email);
                if (existingUser != null && existingUser.Id != user.Id)
                {
                    ModelState.AddModelError("Email", "Bu e-posta adresi zaten kullanılmaktadır.");
                    ViewData["ActiveMenu"] = "Profile";
                    ViewData["Breadcrumb"] = "Hesap Bilgileri";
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

                    ViewData["ActiveMenu"] = "Profile";
                    ViewData["Breadcrumb"] = "Hesap Bilgileri";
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
                            _ => error.Description
                        };
                        ModelState.AddModelError("", message);
                    }

                    ViewData["ActiveMenu"] = "Profile";
                    ViewData["Breadcrumb"] = "Hesap Bilgileri";
                    return View(model);
                }
            }

            TempData["Success"] = "Profil bilgileriniz başarıyla güncellendi.";
            return RedirectToAction(nameof(Profile));
        }
    }
}