namespace TT.Domain.Exceptions
{
    public class SubscriptionLimitException : Exception
    {
        public SubscriptionLimitException()
            : base("Plan limitinize ulastiniz. Planinizi yukseltin.")
        {
        }

        public SubscriptionLimitException(string message)
            : base(message)
        {
        }

        public SubscriptionLimitException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
