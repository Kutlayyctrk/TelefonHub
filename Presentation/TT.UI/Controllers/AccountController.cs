using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TT.Application.DTOs.Account;
using TT.Application.Services;
using TT.Domain.Constants;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.UI.Models;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using System.Text;
using TT.Domain.Utilities;
namespace TT.UI.Controllers
{
    [AllowAnonymous]
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IAccountService _accountService;
        private readonly IEmailService _emailService;
        private readonly ISubscriptionService _subscriptionService;
        private readonly IAdminAlertService _adminAlert;
        private readonly ILogger<AccountController> _logger;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IAccountService accountService,
            IEmailService emailService,
            ISubscriptionService subscriptionService,
            IAdminAlertService adminAlert,
            ILogger<AccountController> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _accountService = accountService;
            _emailService = emailService;
            _subscriptionService = subscriptionService;
            _adminAlert = adminAlert;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                if (User.IsInRole(RoleConstants.SuperAdmin))
                    return Redirect("/Admin/Dashboard");

                return RedirectToAction("Index", "Home");
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("login")]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            if (!ModelState.IsValid)
                return View(model);

            ApplicationUser user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                ModelState.AddModelError("", "E-posta veya şifre hatalı.");
                return View(model);
            }

            if (user.TenantId == null)
            {
                // SuperAdmin users: authenticate and redirect to destination selection
                bool isSuperAdmin = await _userManager.IsInRoleAsync(user, RoleConstants.SuperAdmin);
                if (isSuperAdmin)
                {
                    Microsoft.AspNetCore.Identity.SignInResult superAdminResult = await _signInManager.PasswordSignInAsync(user, model.Password, isPersistent: true, lockoutOnFailure: true);
                    if (superAdminResult.Succeeded)
                    {
                        user.LastLoginDate = TTDateTime.Now;
                        await _userManager.UpdateAsync(user);
                        return RedirectToAction("SelectDestination", "SuperAdmin");
                    }

                    if (superAdminResult.IsLockedOut)
                        ModelState.AddModelError("", "Hesabınız geçici olarak kilitlendi. Lütfen birkaç dakika sonra tekrar deneyin.");
                    else if (superAdminResult.IsNotAllowed)
                        ModelState.AddModelError("", "E-posta adresiniz henüz onaylanmamış. Lütfen gelen kutunuzu kontrol edin.");
                    else
                        ModelState.AddModelError("", "E-posta veya şifre hatalı.");

                    return View(model);
                }

                // TenantOwner (Multi-Branch Owner) check — before tenant rejection
                if (user.TenantOwnerId.HasValue && user.TenantOwnerId.Value > 0)
                {
                    Microsoft.AspNetCore.Identity.SignInResult ownerResult = await _signInManager.PasswordSignInAsync(user, model.Password, isPersistent: true, lockoutOnFailure: true);
                    if (ownerResult.Succeeded)
                    {
                        user.LastLoginDate = TTDateTime.Now;
                        await _userManager.UpdateAsync(user);
                        return RedirectToAction("Index", "OwnerDashboard");
                    }

                    if (ownerResult.IsLockedOut)
                        ModelState.AddModelError("", "Hesabınız geçici olarak kilitlendi. Lütfen birkaç dakika sonra tekrar deneyin.");
                    else if (ownerResult.IsNotAllowed)
                        ModelState.AddModelError("", "E-posta adresiniz henüz onaylanmamış. Lütfen gelen kutunuzu kontrol edin.");
                    else
                        ModelState.AddModelError("", "E-posta veya şifre hatalı.");

                    return View(model);
                }

                // Reject non-SuperAdmin users that have no tenant assigned
                ModelState.AddModelError("", "Hesabınıza atanmış bir işletme bulunamadı. Lütfen yöneticinize başvurun.");
                return View(model);
            }

            // TenantOwner (patron): clear leftover TenantId BEFORE sign-in so claims are generated correctly
            if (user.TenantOwnerId.HasValue && user.TenantOwnerId.Value > 0 && user.TenantId.HasValue)
            {
                var ownerService = HttpContext.RequestServices.GetRequiredService<ITenantOwnerService>();
                await ownerService.ClearOwnerTenantAsync(user.Id);
                user.TenantId = null;
            }

            Microsoft.AspNetCore.Identity.SignInResult result = await _signInManager.PasswordSignInAsync(user, model.Password, isPersistent: true, lockoutOnFailure: true);

            if (result.Succeeded)
            {
                user.LastLoginDate = TTDateTime.Now;
                await _userManager.UpdateAsync(user);

                // TenantOwner (patron) → OwnerDashboard
                if (user.TenantOwnerId.HasValue && user.TenantOwnerId.Value > 0)
                {
                    if (returnUrl != null)
                        return LocalRedirect(returnUrl);

                    return RedirectToAction("Index", "OwnerDashboard");
                }

                if (returnUrl != null)
                    return LocalRedirect(returnUrl);

                // Teknisyen-only users go directly to Repairs
                bool hasYonetici = user.TenantRole.HasFlag(TenantRole.Yonetici);
                bool hasKasiyer = user.TenantRole.HasFlag(TenantRole.Kasiyer);
                bool hasTeknisyen = user.TenantRole.HasFlag(TenantRole.Teknisyen);
                if (hasTeknisyen && !hasYonetici && !hasKasiyer)
                    return RedirectToAction("Index", "Repair");

                return RedirectToAction("Index", "Home");
            }

            if (result.IsLockedOut)
                ModelState.AddModelError("", "Hesabınız geçici olarak kilitlendi. Lütfen birkaç dakika sonra tekrar deneyin.");
            else if (result.IsNotAllowed)
                ModelState.AddModelError("", "E-posta adresiniz henüz onaylanmamış. Lütfen gelen kutunuzu kontrol edin.");
            else
                ModelState.AddModelError("", "E-posta veya şifre hatalı.");

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Register()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
                return RedirectToAction("Index", "Home");

            var planDef = await _subscriptionService.GetPlanDefinitionAsync(SubscriptionPlan.Trial);
            ViewBag.TrialDays = planDef?.TrialDays ?? 3;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("login")]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            async Task SetTrialDaysAsync()
            {
                var planDef = await _subscriptionService.GetPlanDefinitionAsync(SubscriptionPlan.Trial);
                ViewBag.TrialDays = planDef?.TrialDays ?? 3;
            }

            if (!ModelState.IsValid)
            {
                await SetTrialDaysAsync();
                return View(model);
            }

            try
            {
                RegisterDto dto = new RegisterDto
                {
                    CompanyName = model.CompanyName,
                    FullName = model.FullName,
                    Email = model.Email,
                    Phone = model.Phone,
                    Password = model.Password,
                    Address = model.Address
                };

                RegisterResultDto? result = await _accountService.RegisterAsync(dto);

                if (result.Succeeded)
                {
                    var user = await _userManager.FindByEmailAsync(model.Email);
                    var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                    token = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
                    var confirmationLink = Url.Action("ConfirmEmail", "Account", new { userId = user.Id, token = token }, Request.Scheme);
                    
                    await _emailService.SendActivationEmailAsync(model.Email, confirmationLink!);

                    // Admin alert: new registration
                    await _adminAlert.SendAlertAsync(
                        "Yeni Hesap Kaydı",
                        "Yeni Kullanıcı Kaydoldu",
                        $"Firma: {model.CompanyName}\nAd Soyad: {model.FullName}\nE-posta: {model.Email}\nTelefon: {model.Phone}");

                    TempData["SuccessMessage"] = "Kayıt başarılı! Lütfen hesabınızı aktifleştirmek için e-posta adresinizi kontrol edin.";
                    return RedirectToAction("Login");
                }

                foreach (string? error in result.Errors)
                    ModelState.AddModelError("", error);
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Registration failed: {Error}", ex.Message);
                ModelState.AddModelError("", "Kayıt sırasında bir hata oluştu. Lütfen tekrar deneyin.");
            }

            await SetTrialDaysAsync();
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> ConfirmEmail(string userId, string token)
        {
            if (userId == null || token == null)
                return RedirectToAction("Index", "Home");

            token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
            var result = await _accountService.ConfirmEmailAsync(userId, token);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "E-posta adresiniz başarıyla onaylandı. Şimdi giriş yapabilirsiniz.";
                return RedirectToAction("Login");
            }

            return View("Error");
        }

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(string emailOrPhone)
        {
            if (string.IsNullOrEmpty(emailOrPhone))
            {
                ModelState.AddModelError("", "Lütfen e-posta veya telefon numaranızı giriniz.");
                return View();
            }

            var token = await _accountService.GeneratePasswordResetTokenAsync(emailOrPhone);
            if (token != null)
            {
                ApplicationUser? user = null;
                if (emailOrPhone.Contains("@"))
                    user = await _userManager.FindByEmailAsync(emailOrPhone);
                else
                    user = _userManager.Users.FirstOrDefault(u => u.PhoneNumber == emailOrPhone);

                if (user?.Email != null)
                {
                    token = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
                    var resetLink = Url.Action("ResetPassword", "Account", new { email = user.Email, token = token }, Request.Scheme);
                    
                    await _emailService.SendPasswordResetEmailAsync(user.Email, resetLink!);
                }
            }

            // Güvenlik gereği kullanıcı var olmasa bile aynı mesajı gösteriyoruz
            TempData["SuccessMessage"] = "Şifre sıfırlama linki e-posta adresinize gönderildi (Eğer kayıtlıysanız).";
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult ResetPassword(string email, string token)
        {
            if (email == null || token == null)
                return RedirectToAction("Login");

            var model = new ResetPasswordViewModel { Email = email, Token = token };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                // Don't reveal that the user does not exist
                TempData["SuccessMessage"] = "Şifreniz başarıyla sıfırlandı. Yeni şifrenizle giriş yapabilirsiniz.";
                return RedirectToAction("Login");
            }

            var decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(model.Token));
            var result = await _userManager.ResetPasswordAsync(user, decodedToken, model.NewPassword);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Şifreniz başarıyla sıfırlandı. Yeni şifrenizle giriş yapabilirsiniz.";
                return RedirectToAction("Login");
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login");
        }

        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}