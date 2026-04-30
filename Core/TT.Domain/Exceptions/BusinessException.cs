namespace TT.Domain.Exceptions
{
    public class BusinessException : Exception
    {
        public BusinessException()
            : base("Bir iþ kuralý ihlali oluþtu.")
        {
        }

        public BusinessException(string message)
            : base(message)
        {
        }

        public BusinessException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
