namespace QuickCommerceApp.Exceptions
{
    public class ExpiredBatchException : QuickCommerceException
    {
        public ExpiredBatchException()
        {
        }

        public ExpiredBatchException(string message)
            : base(message)
        {
        }

        public ExpiredBatchException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
