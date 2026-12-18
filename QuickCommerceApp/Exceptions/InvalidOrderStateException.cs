namespace QuickCommerceApp.Exceptions
{
    public class InvalidOrderStateException : QuickCommerceException
    {
        public InvalidOrderStateException()
        {
        }

        public InvalidOrderStateException(string message)
            : base(message)
        {
        }

        public InvalidOrderStateException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
