namespace QuickCommerceApp.Exceptions
{
    public class QuickCommerceException : Exception
    {
        public QuickCommerceException()
        {
        }

        public QuickCommerceException(string message)
            : base(message)
        {
        }

        public QuickCommerceException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
