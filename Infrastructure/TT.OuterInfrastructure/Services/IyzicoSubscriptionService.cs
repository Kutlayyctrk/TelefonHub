using System.Net.Http.Headers;
using Iyzipay;
using Iyzipay.Model.V2.Subscription;
using Iyzipay.Request.V2.Subscription;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TT.Application.DTOs.Iyzico;
using TT.Application.Services;

namespace TT.OuterInfrastructure.Services
{
    public class IyzicoSubscriptionService : IIyzicoSubscriptionService
    {
        private readonly Iyzipay.Options _options;
        private readonly ILogger<IyzicoSubscriptionService> _logger;

        public IyzicoSubscriptionService(
            IOptions<IyzicoSettings> settings,
            ILogger<IyzicoSubscriptionService> logger)
        {
            _logger = logger;
            var s = settings.Value;

            _logger.LogWarning("Iyzico config ? ApiKey starts with: {Start}, SecretKey length: {Len}, BaseUrl: {Url}",
                s.ApiKey.Length > 8 ? s.ApiKey[..8] + "..." : "(empty)",
                s.SecretKey?.Length ?? 0,
                s.BaseUrl);

            _options = new Iyzipay.Options
            {
                ApiKey = s.ApiKey,
                SecretKey = s.SecretKey,
                BaseUrl = s.BaseUrl.TrimEnd('/')
            };
        }

        public async Task<string?> CreateProductAsync(string name, string description)
        {
            try
            {
                var request = new CreateProductRequest
                {
                    Locale = "tr",
                    ConversationId = Guid.NewGuid().ToString(),
                    Name = name,
                    Description = description
                };

                _logger.LogInformation("Iyzico CreateProduct: {Name}", name);

                var result = Product.Create(request, _options);

                _logger.LogInformation("Iyzico CreateProduct result: Status={Status}, ErrorMessage={Error}, ErrorCode={Code}",
                    result.Status, result.ErrorMessage, result.ErrorCode);

                if (result.Status == "success" && result.Data != null)
                {
                    _logger.LogInformation("Iyzico product created: {ReferenceCode}", result.Data.ReferenceCode);
                    return result.Data.ReferenceCode;
                }

                // ErrorCode 201001 = "Ürün zaten var." — mevcut ürünü listeden bul
                if (result.ErrorCode == "201001")
                {
                    _logger.LogInformation("Product already exists, retrieving from product list...");
                    var existingRef = FindExistingProductReferenceCode(name);
                    if (!string.IsNullOrEmpty(existingRef))
                    {
                        _logger.LogInformation("Found existing product: {ReferenceCode}", existingRef);
                        return existingRef;
                    }
                    _logger.LogWarning("Product exists on Iyzico but could not be found in product list.");
                }

                _logger.LogWarning("Iyzico product creation failed: {Error} (Code: {Code})", result.ErrorMessage, result.ErrorCode);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Iyzico CreateProduct exception");
                return null;
            }
        }

        private string? FindExistingProductReferenceCode(string productName)
        {
            try
            {
                var listRequest = new PagingRequest
                {
                    Locale = "tr",
                    ConversationId = Guid.NewGuid().ToString(),
                    Page = 1,
                    Count = 50
                };

                var listResult = Product.RetrieveAll(listRequest, _options);

                _logger.LogInformation("Iyzico Product.RetrieveAll result: Status={Status}, Count={Count}",
                    listResult.Status, listResult.Data?.Items?.Count ?? 0);

                if (listResult.Status == "success" && listResult.Data?.Items != null)
                {
                    var match = listResult.Data.Items.FirstOrDefault(p =>
                        string.Equals(p.Name, productName, StringComparison.OrdinalIgnoreCase));

                    return match?.ReferenceCode;
                }

                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Iyzico FindExistingProduct exception");
                return null;
            }
        }

        public async Task<string?> CreatePlanAsync(
            string productReferenceCode,
            string planName,
            decimal price,
            string currencyCode = "TRY",
            int paymentIntervalCount = 1,
            string paymentInterval = "MONTHLY")
        {
            try
            {
                var request = new CreatePlanRequest
                {
                    Locale = "tr",
                    ConversationId = Guid.NewGuid().ToString(),
                    ProductReferenceCode = productReferenceCode,
                    Name = planName,
                    Price = price.ToString("F2", System.Globalization.CultureInfo.InvariantCulture),
                    CurrencyCode = currencyCode,
                    PaymentInterval = paymentInterval,
                    PaymentIntervalCount = paymentIntervalCount,
                    PlanPaymentType = "RECURRING"
                };

                _logger.LogInformation("Iyzico CreatePlan: {Name} Price={Price} for Product={Product}",
                    planName, request.Price, productReferenceCode);

                var result = Plan.Create(request, _options);

                _logger.LogInformation("Iyzico CreatePlan result: Status={Status}, ErrorMessage={Error}",
                    result.Status, result.ErrorMessage);

                if (result.Status == "success" && result.Data != null)
                {
                    _logger.LogInformation("Iyzico plan created: {ReferenceCode}", result.Data.ReferenceCode);
                    return result.Data.ReferenceCode;
                }

                _logger.LogWarning("Iyzico plan creation failed: {Error}", result.ErrorMessage);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Iyzico CreatePlan exception");
                return null;
            }
        }

        public async Task<IyzicoSubscriptionInitResult> InitializeCheckoutFormAsync(
            string pricingPlanReferenceCode,
            string customerEmail,
            string customerName,
            string customerSurname,
            string customerPhone,
            string customerIdentityNumber,
            string customerAddress,
            string customerCity,
            string customerCountry,
            string callbackUrl,
            string conversationId)
        {
            try
            {
                var request = new InitializeCheckoutFormRequest
                {
                    Locale = "tr",
                    ConversationId = conversationId,
                    CallbackUrl = callbackUrl,
                    PricingPlanReferenceCode = pricingPlanReferenceCode,
                    SubscriptionInitialStatus = "ACTIVE",
                    Customer = new CheckoutFormCustomer
                    {
                        Name = customerName,
                        Surname = customerSurname,
                        Email = customerEmail,
                        GsmNumber = customerPhone,
                        IdentityNumber = customerIdentityNumber,
                        BillingAddress = new Iyzipay.Model.Address
                        {
                            ContactName = $"{customerName} {customerSurname}",
                            City = customerCity,
                            Country = customerCountry,
                            Description = customerAddress,
                            ZipCode = "010101"
                        },
                        ShippingAddress = new Iyzipay.Model.Address
                        {
                            ContactName = $"{customerName} {customerSurname}",
                            City = customerCity,
                            Country = customerCountry,
                            Description = customerAddress,
                            ZipCode = "010101"
                        }
                    }
                };

                _logger.LogInformation("Iyzico InitializeCheckoutForm request: PlanRef={PlanRef}, Email={Email}, Name={Name}, Surname={Surname}, Phone={Phone}, City={City}, CallbackUrl={CallbackUrl}, ConversationId={ConversationId}",
                    pricingPlanReferenceCode, customerEmail, customerName, customerSurname, customerPhone, customerCity, callbackUrl, conversationId);

                var result = Subscription.InitializeCheckoutForm(request, _options);

                _logger.LogInformation("Iyzico InitializeCheckoutForm response: Status={Status}, ErrorMessage={Error}, ErrorCode={Code}, HasContent={HasContent}, Token={Token}, ConversationId={ConversationId}",
                    result.Status, result.ErrorMessage, result.ErrorCode, !string.IsNullOrEmpty(result.CheckoutFormContent), result.Token, conversationId);

                if (result.Status == "success" && !string.IsNullOrEmpty(result.CheckoutFormContent))
                {
                    return new IyzicoSubscriptionInitResult
                    {
                        Success = true,
                        CheckoutFormContent = result.CheckoutFormContent,
                        Token = result.Token
                    };
                }

                return new IyzicoSubscriptionInitResult
                {
                    Success = false,
                    ErrorMessage = result.ErrorMessage ?? "Iyzico baglanti hatasi."
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Iyzico InitializeCheckoutForm exception");
                return new IyzicoSubscriptionInitResult { Success = false, ErrorMessage = "Iyzico baglanti hatasi." };
            }
        }

        public async Task<IyzicoSubscriptionResultDto> RetrieveCheckoutFormResultAsync(string token)
        {
            try
            {
                var request = new GetCheckoutFormResultRequest
                {
                    Locale = "tr",
                    ConversationId = Guid.NewGuid().ToString(),
                    Token = token
                };

                var result = Subscription.GetCheckoutFormResult(request, _options);

                _logger.LogInformation("Iyzico GetCheckoutFormResult: Status={Status}, ErrorMessage={Error}, ErrorCode={Code}",
                    result.Status, result.ErrorMessage, result.ErrorCode);

                if (result.Status == "success" && result.Data != null)
                {
                    _logger.LogInformation("Iyzico subscription created: RefCode={RefCode}, CustomerRef={CustomerRef}",
                        result.Data.ReferenceCode, result.Data.CustomerReferenceCode);
                    return new IyzicoSubscriptionResultDto
                    {
                        Success = true,
                        SubscriptionReferenceCode = result.Data.ReferenceCode,
                        CustomerReferenceCode = result.Data.CustomerReferenceCode
                    };
                }

                _logger.LogWarning("Iyzico payment verification failed: {Error} (Code: {Code})", result.ErrorMessage, result.ErrorCode);
                return new IyzicoSubscriptionResultDto
                {
                    Success = false,
                    ErrorMessage = result.ErrorMessage ?? "Odeme dogrulama basarisiz."
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Iyzico RetrieveCheckoutFormResult exception");
                return new IyzicoSubscriptionResultDto { Success = false, ErrorMessage = "Odeme dogrulama basarisiz." };
            }
        }

        public async Task<bool> CancelSubscriptionAsync(string subscriptionReferenceCode)
        {
            try
            {
                var request = new CancelSubscriptionRequest
                {
                    Locale = "tr",
                    ConversationId = Guid.NewGuid().ToString(),
                    SubscriptionReferenceCode = subscriptionReferenceCode
                };

                var result = Subscription.Cancel(request, _options);

                if (result.Status == "success")
                {
                    _logger.LogInformation("Iyzico subscription cancelled: {Ref}", subscriptionReferenceCode);
                    return true;
                }

                _logger.LogWarning("Iyzico subscription cancel failed: {Error}", result.ErrorMessage);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Iyzico CancelSubscription exception");
                return false;
            }
        }

        public async Task<IyzicoSubscriptionDetailDto?> GetSubscriptionDetailAsync(string subscriptionReferenceCode)
        {
            try
            {
                var request = new RetrieveSubscriptionRequest
                {
                    Locale = "tr",
                    ConversationId = Guid.NewGuid().ToString(),
                    SubscriptionReferenceCode = subscriptionReferenceCode
                };

                var result = Subscription.Retrieve(request, _options);

                if (result.Status == "success" && result.Data != null)
                {
                    return new IyzicoSubscriptionDetailDto
                    {
                        ReferenceCode = result.Data.ReferenceCode,
                        Status = result.Data.SubscriptionStatus,
                        PlanName = result.Data.PricingPlanReferenceCode
                    };
                }

                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Iyzico GetSubscriptionDetail exception");
                return null;
            }
        }

        public async Task<bool> ActivateSubscriptionAsync(string subscriptionReferenceCode)
        {
            try
            {
                var request = new ActivateSubscriptionRequest
                {
                    Locale = "tr",
                    ConversationId = Guid.NewGuid().ToString(),
                    SubscriptionReferenceCode = subscriptionReferenceCode
                };

                _logger.LogInformation("Iyzico ActivateSubscription: {Ref}", subscriptionReferenceCode);
                var result = Subscription.Activate(request, _options);

                if (result.Status == "success")
                {
                    _logger.LogInformation("Iyzico subscription activated: {Ref}", subscriptionReferenceCode);
                    return true;
                }

                _logger.LogWarning("Iyzico subscription activate failed: {Error} (Code: {Code})", result.ErrorMessage, result.ErrorCode);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Iyzico ActivateSubscription exception");
                return false;
            }
        }
    }
}
