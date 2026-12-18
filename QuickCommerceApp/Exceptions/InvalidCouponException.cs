namespace QuickCommerceApp.Exceptions
{
    public class InvalidCouponException : QuickCommerceException
    {
        public InvalidCouponException()
        {
        }

        public InvalidCouponException(string message)
            : base(message)
        {
        }

        public InvalidCouponException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
