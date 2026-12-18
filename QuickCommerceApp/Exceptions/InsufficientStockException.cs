namespace QuickCommerceApp.Exceptions
{
    public class InsufficientStockException : QuickCommerceException
    {
        public InsufficientStockException()
        {
        }

        public InsufficientStockException(string message)
            : base(message)
        {
        }

        public InsufficientStockException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
