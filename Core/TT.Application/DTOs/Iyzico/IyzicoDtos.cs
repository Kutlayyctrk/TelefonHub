namespace TT.Application.DTOs.Iyzico
{
    public class IyzicoInitializeCheckoutResult
    {
        public bool Success { get; set; }
        public string? CheckoutFormContent { get; set; }
        public string? Token { get; set; }
        public long? TokenExpireTime { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public class IyzicoPaymentResultDto
    {
        public bool Success { get; set; }
        public string? PaymentId { get; set; }
        public decimal? PaidPrice { get; set; }
        public string? ErrorMessage { get; set; }
        public string? IyzicoReferenceCode { get; set; }
    }

    public class IyzicoSubscriptionInitResult
    {
        public bool Success { get; set; }
        public string? CheckoutFormContent { get; set; }
        public string? Token { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public class IyzicoSubscriptionResultDto
    {
        public bool Success { get; set; }
        public string? SubscriptionReferenceCode { get; set; }
        public string? CustomerReferenceCode { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public class IyzicoWebhookPayload
    {
        public string? IyziEventType { get; set; }
        public string? SubscriptionReferenceCode { get; set; }
        public string? CustomerReferenceCode { get; set; }
        public string? PricingPlanReferenceCode { get; set; }
        public string? OrderReferenceCode { get; set; }
        public string? IyziReferenceCode { get; set; }
    }
}
