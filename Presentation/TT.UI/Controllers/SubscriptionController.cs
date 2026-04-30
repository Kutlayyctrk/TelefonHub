using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TT.Application.DTOs.Iyzico;
using TT.Application.DTOs.PromoCode;
using TT.Application.DTOs.SmsPackage;
using TT.Application.DTOs.SubscriptionRenewal;
using TT.Application.Services;
using TT.Domain.Constants;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Domain.Utilities;
using TT.UI.Models;

namespace TT.UI.Controllers
{
    [Authorize]
    public class SubscriptionController : Controller
    {
        private readonly ISubscriptionService _subscriptionService;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ISubscriptionRenewalService _renewalService;
        private readonly IPromoCodeService _promoCodeService;
        private readonly ISmsPackageService _smsPackageService;
        private readonly IWebHostEnvironment _env;
        private readonly IImageService _imageService;
        private readonly IIyzicoSubscriptionService _iyzicoService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<SubscriptionController> _logger;

        public SubscriptionController(
            ISubscriptionService subscriptionService,
            SignInManager<ApplicationUser> signInManager,
            ISubscriptionRenewalService renewalService,
            IPromoCodeService promoCodeService,
            ISmsPackageService smsPackageService,
            IWebHostEnvironment env,
            IImageService imageService,
            IIyzicoSubscriptionService iyzicoService,
            IConfiguration configuration,
            ILogger<SubscriptionController> logger)
        {
            _subscriptionService = subscriptionService;
            _signInManager = signInManager;
            _renewalService = renewalService;
            _promoCodeService = promoCodeService;
            _smsPackageService = smsPackageService;
            _env = env;
            _imageService = imageService;
            _iyzicoService = iyzicoService;
            _configuration = configuration;
            _logger = logger;
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Expired()
        {
            string? tenantIdClaim = User.FindFirst(ClaimConstants.TenantId)?.Value;
            SubscriptionExpiredViewModel model = new SubscriptionExpiredViewModel();

            SubscriptionPlanDefinition? trialPlanDef = await _subscriptionService.GetPlanDefinitionAsync(SubscriptionPlan.Trial);
            model.TrialDays = trialPlanDef?.TrialDays ?? 3;

            if (!string.IsNullOrEmpty(tenantIdClaim) && int.TryParse(tenantIdClaim, out int tenantId))
            {
                SubscriptionInfoDto? info = await _subscriptionService.GetSubscriptionInfoAsync(tenantId);

                if (info != null)
                {
                    model.CompanyName = info.CompanyName;
                    model.IsTrial = info.Plan == SubscriptionPlan.Trial;
                    model.PlanName = info.Plan.ToString();
                    model.ExpiredDate = info.Plan != SubscriptionPlan.Trial
                        ? info.SubscriptionEndDate ?? info.TrialEndDate
                        : info.TrialEndDate;
                }
            }

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Renew(string? plan, string? billing, string? promo)
        {
            string? tenantIdClaim = User.FindFirst(ClaimConstants.TenantId)?.Value;
            SubscriptionPlan currentPlan = SubscriptionPlan.Trial;
            bool hasPendingRequest = false;
            bool hasActiveSubscription = false;
            DateTime? subscriptionEndDate = null;
            bool isSubscriptionCancelled = false;
            if (!string.IsNullOrEmpty(tenantIdClaim) && int.TryParse(tenantIdClaim, out int tid))
            {
                SubscriptionInfoDto? info = await _subscriptionService.GetSubscriptionInfoAsync(tid);
                if (info != null)
                {
                    bool isExpired = info.Plan != SubscriptionPlan.Trial 
                        ? (info.SubscriptionEndDate ?? info.TrialEndDate) < TTDateTime.Now
                        : info.TrialEndDate < TTDateTime.Now;

                    currentPlan = isExpired ? SubscriptionPlan.Trial : info.Plan;
                    isSubscriptionCancelled = info.IsSubscriptionCancelled;

                    // Aktif aboneliği olan kullanıcılar (Trial hariç) yeni abonelik alamaz
                    // Ancak abonelik bitiş tarihine 7 gün veya daha az kaldıysa yenileme talebine izin ver
                    if (!isExpired && info.Plan != SubscriptionPlan.Trial)
                    {
                        hasActiveSubscription = true;
                        subscriptionEndDate = info.SubscriptionEndDate;
                    }
                }

                hasPendingRequest = await _renewalService.HasPendingRequestAsync(tid);
            }

            List<SubscriptionPlanViewModel> plans = await GetAvailablePlansAsync(currentPlan);

            // If a plan is selected and user has active subscription,
            // allow showing the payment page by clearing hasActiveSubscription
            // - Upgrade: selected plan is higher than current
            // - Cancelled: user wants to resubscribe
            if (hasActiveSubscription && !string.IsNullOrEmpty(plan)
                && Enum.TryParse<SubscriptionPlan>(plan, true, out var selectedUpgradePlan))
            {
                if (isSubscriptionCancelled || (int)selectedUpgradePlan > (int)currentPlan)
                {
                    hasActiveSubscription = false;
                }
            }

            ViewData["Title"] = "Abonelik Y\u00fckselt";
            ViewData["Breadcrumb"] = "Abonelik Y\u00fckselt";
            ViewBag.SelectedPlan = plan;
            ViewBag.TenantId = tenantIdClaim;
            ViewBag.CurrentPlan = currentPlan;
            ViewBag.HasPendingRequest = hasPendingRequest;
            ViewBag.HasActiveSubscription = hasActiveSubscription;
            ViewBag.SubscriptionEndDate = subscriptionEndDate;
            ViewBag.IsSubscriptionCancelled = isSubscriptionCancelled;

            return View(plans);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitRenewal(string selectedPlan, string billingPeriod, string? promoCode, string? ownerSurname, string? identityNumber)
        {
            string? tenantIdClaim = User.FindFirst(ClaimConstants.TenantId)?.Value;
            if (string.IsNullOrEmpty(tenantIdClaim) || !int.TryParse(tenantIdClaim, out int tenantId) || tenantId <= 0)
            {
                TempData["Error"] = "Kiracı bilgisi bulunamadı.";
                return RedirectToAction(nameof(Renew));
            }

            if (string.IsNullOrWhiteSpace(selectedPlan))
            {
                TempData["Error"] = "Lütfen bir plan seçin.";
                return RedirectToAction(nameof(Renew));
            }

            // Aktif aboneliği olan kullanıcılar:
            // - Üst pakete geçebilir (mevcut iyzico abonelik iptal + yeni başlat)
            // - Aynı plan veya alt pakete geçemez
            // - Abonelik bitiş tarihine 7 gün kala yenileme yapabilir
            SubscriptionInfoDto? info = await _subscriptionService.GetSubscriptionInfoAsync(tenantId);
            if (info != null && info.Plan != SubscriptionPlan.Trial)
            {
                bool isExpired = (info.SubscriptionEndDate ?? info.TrialEndDate) < TTDateTime.Now;
                if (!isExpired)
                {
                    if (info.IsSubscriptionCancelled)
                    {
                        // Cancelled subscription: allow resubscription to any plan
                        // Cancel existing iyzico subscription if present
                        if (!string.IsNullOrEmpty(info.IyzicoSubscriptionReferenceCode))
                        {
                            await _iyzicoService.CancelSubscriptionAsync(info.IyzicoSubscriptionReferenceCode);
                        }
                    }
                    else
                    {
                        // Active subscription: only allow upgrade to higher plan
                        if (!Enum.TryParse<SubscriptionPlan>(selectedPlan, true, out var requestedPlan))
                        {
                            TempData["Error"] = "Ge\u00e7ersiz plan se\u00e7imi.";
                            return RedirectToAction(nameof(Renew));
                        }

                        if ((int)requestedPlan > (int)info.Plan)
                        {
                            // Upgrade: cancel old iyzico subscription first
                            if (!string.IsNullOrEmpty(info.IyzicoSubscriptionReferenceCode))
                            {
                                await _iyzicoService.CancelSubscriptionAsync(info.IyzicoSubscriptionReferenceCode);
                            }
                        }
                        else
                        {
                            TempData["Error"] = "Aktif aboneli\u011finiz devam ederken ayn\u0131 veya alt pakete ge\u00e7emezsiniz.";
                            return RedirectToAction(nameof(Renew));
                        }
                    }
                }
            }

            // Resolve the Iyzico pricing plan reference code from the selected plan
            if (!Enum.TryParse<SubscriptionPlan>(selectedPlan, true, out var parsedPlan))
            {
                TempData["Error"] = "Geçersiz plan seçimi.";
                return RedirectToAction(nameof(Renew));
            }

            var planDef = await _subscriptionService.GetPlanDefinitionAsync(parsedPlan);
            if (planDef == null || string.IsNullOrEmpty(planDef.IyzicoPricingPlanReferenceCode))
            {
                TempData["Error"] = "Bu plan için ödeme yapılandırması henüz tamamlanmamış. Lütfen yöneticiyle iletişime geçin.";
                return RedirectToAction(nameof(Renew));
            }

            // Get tenant info for customer details
            var tenant = await _subscriptionService.GetTenantPaymentInfoAsync(tenantId);

            if (tenant == null)
            {
                TempData["Error"] = "Kiracı bilgisi bulunamadı.";
                return RedirectToAction(nameof(Renew));
            }

            // Save identity info from form to tenant for future use
            var effectiveSurname = !string.IsNullOrWhiteSpace(ownerSurname) ? ownerSurname.Trim() : tenant.OwnerSurname;
            var effectiveIdentity = !string.IsNullOrWhiteSpace(identityNumber) ? identityNumber.Trim() : tenant.IdentityNumber;

            if (!string.IsNullOrWhiteSpace(ownerSurname) || !string.IsNullOrWhiteSpace(identityNumber))
            {
                await _subscriptionService.UpdateTenantPaymentIdentityAsync(tenantId, effectiveSurname, effectiveIdentity);
            }

            if (string.IsNullOrWhiteSpace(effectiveSurname) || string.IsNullOrWhiteSpace(effectiveIdentity) || effectiveIdentity.Length != 11)
            {
                TempData["Error"] = "Lütfen geçerli bir Ad Soyad ve 11 haneli TC Kimlik Numarası girin.";
                return RedirectToAction(nameof(Renew), new { plan = selectedPlan });
            }

            // Split name: last word is surname, rest is name
            var nameParts = effectiveSurname.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var customerName = nameParts.Length > 1 ? string.Join(" ", nameParts[..^1]) : effectiveSurname;
            var customerSurname = nameParts.Length > 1 ? nameParts[^1] : effectiveSurname;

            var callbackUrl = Url.Action("IyzicoCallback", "Subscription", null, "https")!;
            var conversationId = $"T{tenantId}-{parsedPlan}-{DateTime.UtcNow.Ticks}";

            // iyzico requires phone in +90XXXXXXXXXX format
            var phone = NormalizePhoneForIyzico(tenant.Phone);

            var result = await _iyzicoService.InitializeCheckoutFormAsync(
                pricingPlanReferenceCode: planDef.IyzicoPricingPlanReferenceCode,
                customerEmail: tenant.Email,
                customerName: customerName,
                customerSurname: customerSurname,
                customerPhone: phone,
                customerIdentityNumber: effectiveIdentity,
                customerAddress: tenant.Address ?? "Adres bilgisi",
                customerCity: tenant.City ?? "\u0130stanbul",
                customerCountry: "T\u00fcrkiye",
                callbackUrl: callbackUrl,
                conversationId: conversationId);

            if (!result.Success || string.IsNullOrEmpty(result.CheckoutFormContent))
            {
                TempData["Error"] = result.ErrorMessage ?? "Ödeme formu oluşturulamadı. Lütfen tekrar deneyin.";
                return RedirectToAction(nameof(Renew), new { plan = selectedPlan });
            }

            // Save the token and selected plan to tenant for callback verification
            await _subscriptionService.SavePaymentTokenAsync(tenantId, result.Token!, planDef.Id);

            return View("IyzicoCheckout", new IyzicoCheckoutViewModel
            {
                CheckoutFormContent = result.CheckoutFormContent,
                PlanName = planDef.DisplayName,
                PlanPrice = planDef.MonthlyPrice
            });
        }

        [AllowAnonymous]
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> IyzicoCallback()
        {
            var token = Request.Form["token"].ToString();
            if (string.IsNullOrEmpty(token))
            {
                TempData["Error"] = "Ödeme doğrulama başarısız. Token bulunamadı.";
                return RedirectToAction(nameof(Renew));
            }

            var callbackResult = await _subscriptionService.ProcessPaymentCallbackAsync(token, _iyzicoService);

            if (!callbackResult.TenantFound)
            {
                TempData["Error"] = "Ödeme doğrulama başarısız. İlgili hesap bulunamadı.";
                return RedirectToAction(nameof(Renew));
            }

            if (!callbackResult.PaymentSuccess)
            {
                TempData["Error"] = callbackResult.ErrorMessage;
                return RedirectToAction(nameof(Renew));
            }

            TempData["Success"] = "Ödemeniz başarıyla tamamlandı! Aboneliğiniz aktif edildi.";
            return RedirectToAction(nameof(PaymentSuccess));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelSubscription()
        {
            string? tenantIdClaim = User.FindFirst(ClaimConstants.TenantId)?.Value;
            if (string.IsNullOrEmpty(tenantIdClaim) || !int.TryParse(tenantIdClaim, out int tenantId) || tenantId <= 0)
            {
                TempData["Error"] = "Kirac\u0131 bilgisi bulunamad\u0131.";
                return RedirectToAction(nameof(Renew));
            }

            var (success, errorMessage) = await _subscriptionService.CancelSubscriptionAsync(tenantId, _iyzicoService);

            if (!success)
            {
                TempData["Error"] = errorMessage;
                return RedirectToAction(nameof(Renew));
            }

            TempData["Success"] = "Aboneli\u011finiz iptal edildi. Mevcut d\u00f6nemin sonuna kadar t\u00fcm \u00f6zelliklerden yararlanmaya devam edebilirsiniz.";
            return RedirectToAction(nameof(Renew));
        }

        [AllowAnonymous]
        [HttpPost("api/iyzico/webhook")]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> IyzicoWebhook()
        {
            string body;
            using (var reader = new StreamReader(Request.Body))
            {
                body = await reader.ReadToEndAsync();
            }

            if (string.IsNullOrEmpty(body))
                return Ok();

            try
            {
                var payload = System.Text.Json.JsonSerializer.Deserialize<IyzicoWebhookPayload>(body,
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (payload == null || string.IsNullOrEmpty(payload.SubscriptionReferenceCode))
                    return Ok();

                // Only process ORDER_TYPE events (recurring payment results)
                if (!string.Equals(payload.IyziEventType, "subscription.order.success", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(payload.IyziEventType, "subscription.order.failure", StringComparison.OrdinalIgnoreCase))
                    return Ok();

                var orderStatus = payload.IyziEventType.Contains("success", StringComparison.OrdinalIgnoreCase)
                    ? "SUCCESS"
                    : "FAILURE";

                await _subscriptionService.ProcessWebhookOrderAsync(payload.SubscriptionReferenceCode, orderStatus);
            }
            catch
            {
                // Swallow exceptions to always return 200 to iyzico
            }

            return Ok();
        }

        [HttpGet]
        public IActionResult PaymentSuccess()
        {
            ViewData["Title"] = "Ödeme Başarılı";
            ViewData["Breadcrumb"] = "Ödeme Başarılı";
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ValidatePromoCode([FromBody] ValidatePromoCodeRequest request)
        {
            if (string.IsNullOrWhiteSpace(request?.Code))
                return Json(new { isValid = false, errorMessage = "Lütfen bir promosyon kodu girin." });

            // Resolve the plan to validate against
            SubscriptionPlan targetPlan = SubscriptionPlan.Ekip;
            if (!string.IsNullOrWhiteSpace(request.PlanName))
            {
                targetPlan = request.PlanName switch
                {
                    "Solo" => SubscriptionPlan.Solo,
                    "Ekip" => SubscriptionPlan.Ekip,
                    "Zincir" => SubscriptionPlan.Zincir,
                    _ => SubscriptionPlan.Ekip
                };
            }

            SubscriptionPlanDefinition? planDef = await _subscriptionService.GetPlanDefinitionAsync(targetPlan);
            decimal yearlyPrice = planDef?.YearlyPrice ?? 8170m;
            PromoCodeValidationResultDto result = await _promoCodeService.ValidateAsync(request.Code, yearlyPrice);

            return Json(new
            {
                isValid = result.IsValid,
                discountPercent = result.DiscountPercent,
                discountedPrice = result.DiscountedPrice,
                errorMessage = result.ErrorMessage
            });
        }

        [HttpGet]
        public async Task<IActionResult> MyRequests()
        {
            string? tenantIdClaim = User.FindFirst(ClaimConstants.TenantId)?.Value;
            if (string.IsNullOrEmpty(tenantIdClaim) || !int.TryParse(tenantIdClaim, out int tenantId) || tenantId <= 0)
                return RedirectToAction(nameof(Expired));

            List<RenewalRequestReadDto> requests = await _renewalService.GetRequestsByTenantAsync(tenantId);
            ViewData["Title"] = "Abonelik Taleplerim";
            ViewData["Breadcrumb"] = "Abonelik Taleplerim";
            return View(requests);
        }

        // ── SMS Package ─────────────────────────────────────────────

        [HttpGet]
        public async Task<IActionResult> SmsPackage()
        {
            string? tenantIdClaim = User.FindFirst(ClaimConstants.TenantId)?.Value;
            if (string.IsNullOrEmpty(tenantIdClaim) || !int.TryParse(tenantIdClaim, out int tenantId) || tenantId <= 0)
                return RedirectToAction(nameof(Expired));

            SubscriptionInfoDto? info = await _subscriptionService.GetSubscriptionInfoAsync(tenantId);
            bool hasPendingRequest = await _smsPackageService.HasPendingRequestAsync(tenantId);
            bool hasActivePackage = await _smsPackageService.HasActiveSmsPackageAsync(tenantId);

            ViewData["Title"] = "SMS Paketi";
            ViewData["Breadcrumb"] = "SMS Paketi";
            ViewBag.HasPendingRequest = hasPendingRequest;
            ViewBag.HasActivePackage = hasActivePackage;
            ViewBag.CurrentPlan = info?.Plan ?? SubscriptionPlan.Trial;
            ViewBag.SmsIncludedInPlan = info?.SmsIncludedInPlan ?? false;
            ViewBag.SmsPackageStartDate = info?.SmsPackageStartDate;
            ViewBag.SmsPackageEndDate = info?.SmsPackageEndDate;
            ViewBag.IyzicoSmsSubscriptionReferenceCode = info?.IyzicoSmsSubscriptionReferenceCode;
            ViewBag.IsSmsCancelled = info?.IsSmsCancelled ?? false;

            List<SmsPackageRequestReadDto> requests = await _smsPackageService.GetRequestsByTenantAsync(tenantId);
            return View(requests);
        }

        [HttpGet]
        public async Task<IActionResult> SmsPackagePayment()
        {
            string? tenantIdClaim = User.FindFirst(ClaimConstants.TenantId)?.Value;
            if (string.IsNullOrEmpty(tenantIdClaim) || !int.TryParse(tenantIdClaim, out int tenantId) || tenantId <= 0)
                return RedirectToAction(nameof(Expired));

            SubscriptionInfoDto? info = await _subscriptionService.GetSubscriptionInfoAsync(tenantId);
            if (info == null)
                return RedirectToAction(nameof(Expired));

            if (info.SmsIncludedInPlan)
                return RedirectToAction(nameof(SmsPackage));

            bool hasActivePackage = await _smsPackageService.HasActiveSmsPackageAsync(tenantId);
            if (hasActivePackage && !info.IsSmsCancelled)
                return RedirectToAction(nameof(SmsPackage));

            ViewData["Title"] = "SMS Paketi \u00d6deme";
            ViewData["Breadcrumb"] = "SMS Paketi \u00d6deme";
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitSmsPackageRequest(string? ownerSurname, string? identityNumber)
        {
            string? tenantIdClaim = User.FindFirst(ClaimConstants.TenantId)?.Value;
            if (string.IsNullOrEmpty(tenantIdClaim) || !int.TryParse(tenantIdClaim, out int tenantId) || tenantId <= 0)
            {
                TempData["Error"] = "Kirac\u0131 bilgisi bulunamad\u0131.";
                return RedirectToAction(nameof(SmsPackage));
            }

            var smsPlanRef = _configuration["IyzicoSettings:SmsPricingPlanReferenceCode"];
            if (string.IsNullOrEmpty(smsPlanRef))
            {
                TempData["Error"] = "SMS paketi \u00f6deme yap\u0131land\u0131rmas\u0131 hen\u00fcz tamamlanmam\u0131\u015f.";
                return RedirectToAction(nameof(SmsPackage));
            }

            var tenant = await _subscriptionService.GetTenantPaymentInfoAsync(tenantId);
            if (tenant == null)
            {
                TempData["Error"] = "Kirac\u0131 bilgisi bulunamad\u0131.";
                return RedirectToAction(nameof(SmsPackage));
            }

            // Save identity info from form to tenant for future use
            var effectiveSurname = !string.IsNullOrWhiteSpace(ownerSurname) ? ownerSurname.Trim() : tenant.OwnerSurname;
            var effectiveIdentity = !string.IsNullOrWhiteSpace(identityNumber) ? identityNumber.Trim() : tenant.IdentityNumber;

            if (!string.IsNullOrWhiteSpace(ownerSurname) || !string.IsNullOrWhiteSpace(identityNumber))
            {
                await _subscriptionService.UpdateTenantPaymentIdentityAsync(tenantId, effectiveSurname, effectiveIdentity);
            }

            if (string.IsNullOrWhiteSpace(effectiveSurname) || string.IsNullOrWhiteSpace(effectiveIdentity) || effectiveIdentity.Length != 11)
            {
                TempData["Error"] = "L\u00fctfen ge\u00e7erli bir Ad Soyad ve 11 haneli TC Kimlik Numaras\u0131 girin.";
                return RedirectToAction(nameof(SmsPackagePayment));
            }

            var nameParts = effectiveSurname.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var customerName = nameParts.Length > 1 ? string.Join(" ", nameParts[..^1]) : effectiveSurname;
            var customerSurname = nameParts.Length > 1 ? nameParts[^1] : effectiveSurname;

            var callbackUrl = Url.Action("IyzicoSmsCallback", "Subscription", null, "https")!;
            var conversationId = $"T{tenantId}-SMS-{DateTime.UtcNow.Ticks}";
            var phone = NormalizePhoneForIyzico(tenant.Phone);

            var result = await _iyzicoService.InitializeCheckoutFormAsync(
                pricingPlanReferenceCode: smsPlanRef,
                customerEmail: tenant.Email,
                customerName: customerName,
                customerSurname: customerSurname,
                customerPhone: phone,
                customerIdentityNumber: effectiveIdentity,
                customerAddress: tenant.Address ?? "Adres bilgisi",
                customerCity: tenant.City ?? "\u0130stanbul",
                customerCountry: "T\u00fcrkiye",
                callbackUrl: callbackUrl,
                conversationId: conversationId);

            if (!result.Success || string.IsNullOrEmpty(result.CheckoutFormContent))
            {
                TempData["Error"] = result.ErrorMessage ?? "\u00d6deme formu olu\u015fturulamad\u0131. L\u00fctfen tekrar deneyin.";
                return RedirectToAction(nameof(SmsPackagePayment));
            }

            await _subscriptionService.SaveSmsPaymentTokenAsync(tenantId, result.Token!);

            return View("IyzicoCheckout", new IyzicoCheckoutViewModel
            {
                CheckoutFormContent = result.CheckoutFormContent,
                PlanName = "SMS Paketi",
                PlanPrice = 400m
            });
        }

        [AllowAnonymous]
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> IyzicoSmsCallback()
        {
            var token = Request.Form["token"].ToString();
            _logger.LogInformation("IyzicoSmsCallback received. Token={Token}", string.IsNullOrEmpty(token) ? "EMPTY" : token[..Math.Min(token.Length, 20)] + "...");

            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("IyzicoSmsCallback: Token is empty");
                TempData["Error"] = "\u00d6deme do\u011frulama ba\u015far\u0131s\u0131z. Token bulunamad\u0131.";
                return RedirectToAction(nameof(SmsPackage));
            }

            var callbackResult = await _subscriptionService.ProcessSmsPaymentCallbackAsync(token, _iyzicoService);
            _logger.LogInformation("IyzicoSmsCallback result: TenantFound={TenantFound}, PaymentSuccess={PaymentSuccess}, Error={Error}",
                callbackResult.TenantFound, callbackResult.PaymentSuccess, callbackResult.ErrorMessage);

            if (!callbackResult.TenantFound)
            {
                TempData["Error"] = "\u00d6deme do\u011frulama ba\u015far\u0131s\u0131z. \u0130lgili hesap bulunamad\u0131.";
                return RedirectToAction(nameof(SmsPackage));
            }

            if (!callbackResult.PaymentSuccess)
            {
                TempData["Error"] = callbackResult.ErrorMessage;
                return RedirectToAction(nameof(SmsPackage));
            }

            TempData["Success"] = "\u00d6demeniz ba\u015far\u0131yla tamamland\u0131! SMS paketiniz aktif edildi.";
            return RedirectToAction(nameof(SmsPackage));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelSmsSubscription()
        {
            string? tenantIdClaim = User.FindFirst(ClaimConstants.TenantId)?.Value;
            if (string.IsNullOrEmpty(tenantIdClaim) || !int.TryParse(tenantIdClaim, out int tenantId) || tenantId <= 0)
            {
                TempData["Error"] = "Kirac\u0131 bilgisi bulunamad\u0131.";
                return RedirectToAction(nameof(SmsPackage));
            }

            var (success, errorMessage) = await _subscriptionService.CancelSmsSubscriptionAsync(tenantId, _iyzicoService);

            if (!success)
            {
                TempData["Error"] = errorMessage;
                return RedirectToAction(nameof(SmsPackage));
            }

            TempData["Success"] = "SMS paketiniz iptal edildi. Mevcut d\u00f6nemin sonuna kadar SMS \u00f6zelli\u011finden yararlanmaya devam edebilirsiniz.";
            return RedirectToAction(nameof(SmsPackage));
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login", "Account");
        }

        private async Task<List<SubscriptionPlanViewModel>> GetAvailablePlansAsync(SubscriptionPlan currentPlan)
        {
            List<SubscriptionPlanViewModel> result = new();

            // Show all paid plans (for renewal or plan change)
            SubscriptionPlan[] upgradePlans = ((SubscriptionPlan[])Enum.GetValues(typeof(SubscriptionPlan)))
                .Where(p => p != SubscriptionPlan.Trial)
                .OrderBy(p => (int)p)
                .ToArray();

            foreach (SubscriptionPlan planType in upgradePlans)
            {
                SubscriptionPlanDefinition? def = await _subscriptionService.GetPlanDefinitionAsync(planType);
                if (def == null || def.Status == DataStatus.Passive) continue;

                result.Add(new SubscriptionPlanViewModel
                {
                    PlanType = (int)def.PlanType,
                    Name = def.Name,
                    DisplayName = def.DisplayName,
                    Price = def.MonthlyPrice,
                    YearlyPrice = def.YearlyPrice,
                    DurationMonths = 1,
                    IsPopular = def.PlanType == SubscriptionPlan.Ekip,
                    Features = GetPlanFeatures(def.PlanType)
                });
            }

            return result;
        }

        private static List<string> GetPlanFeatures(SubscriptionPlan plan) => plan switch
        {
            SubscriptionPlan.Solo => new()
            {
                "1 Kullanıcı",
                "Tam Stok Yönetimi",
                "Raporlar & Gider Yönetimi"
            },
            SubscriptionPlan.Ekip => new()
            {
                "3 Kullanıcı",
                "Tam Stok Yönetimi",
                "Tüm Raporlar (Gelir, Gider, Kâr, Trend)",
                "Gider Yönetimi",
                "Personel Rolleri & Hedef Atama",
                "SMS Paketi (Ayrı Satın Alınır)",
                "Mobil Barkodlu Satış",
                "Öncelikli Destek"
            },
            SubscriptionPlan.Zincir => new()
            {
                "Sınırsız Kullanıcı",
                "1'den fazla şubeyi tek panelden yönetim",
                "Tüm Raporlar & Gider Yönetimi",
                "Personel Rolleri & Hedef Atama",
                "SMS Paketi (Ayrı Satın Alınır)",
                "Mobil Barkodlu Satış",
                "Şüpheli İşlem Takibi",
                "Öncelikli Destek"
            },
            _ => new()
        };

        /// <summary>
        /// Normalizes phone number to +90XXXXXXXXXX format required by iyzico.
        /// </summary>
        private static string NormalizePhoneForIyzico(string? phone)
        {
            if (string.IsNullOrWhiteSpace(phone))
                return "+905000000000";

            // Remove spaces, dashes, parentheses
            var digits = new string(phone.Where(char.IsDigit).ToArray());

            // If starts with 90 and has 12 digits (905xxxxxxxxx)
            if (digits.StartsWith("90") && digits.Length == 12)
                return $"+{digits}";

            // If starts with 0 and has 11 digits (05xxxxxxxxx)
            if (digits.StartsWith("0") && digits.Length == 11)
                return $"+9{digits}";

            // If starts with 5 and has 10 digits (5xxxxxxxxx)
            if (digits.StartsWith("5") && digits.Length == 10)
                return $"+90{digits}";

            // Already has + prefix
            if (phone.StartsWith("+") && digits.Length >= 10)
                return $"+{digits}";

            return "+905000000000";
        }
    }
}
