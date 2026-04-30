using TT.Application.DTOs.Iyzico;

namespace TT.Application.Services
{
    public interface IIyzicoSubscriptionService
    {
        /// <summary>
        /// Creates a subscription product (plan group) on Iyzico. Called once during app setup.
        /// Returns the product reference code.
        /// </summary>
        Task<string?> CreateProductAsync(string name, string description);

        /// <summary>
        /// Creates a pricing plan under a product on Iyzico.
        /// Returns the plan reference code.
        /// </summary>
        Task<string?> CreatePlanAsync(string productReferenceCode, string planName, decimal price, string currencyCode = "TRY", int paymentIntervalCount = 1, string paymentInterval = "MONTHLY");

        /// <summary>
        /// Initializes an Iyzico Checkout Form for subscription creation.
        /// The user fills in card info on Iyzico's hosted form.
        /// </summary>
        Task<IyzicoSubscriptionInitResult> InitializeCheckoutFormAsync(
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
            string conversationId);

        /// <summary>
        /// Retrieves the subscription result after Iyzico callback using the token.
        /// </summary>
        Task<IyzicoSubscriptionResultDto> RetrieveCheckoutFormResultAsync(string token);

        /// <summary>
        /// Cancels an active subscription on Iyzico.
        /// </summary>
        Task<bool> CancelSubscriptionAsync(string subscriptionReferenceCode);

        /// <summary>
        /// Retrieves subscription details from Iyzico.
        /// </summary>
        Task<IyzicoSubscriptionDetailDto?> GetSubscriptionDetailAsync(string subscriptionReferenceCode);

        /// <summary>
        /// Activates a PENDING subscription after successful payment.
        /// </summary>
        Task<bool> ActivateSubscriptionAsync(string subscriptionReferenceCode);
    }

    public class IyzicoSubscriptionDetailDto
    {
        public string? ReferenceCode { get; set; }
        public string? Status { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string? PlanName { get; set; }
    }
}
