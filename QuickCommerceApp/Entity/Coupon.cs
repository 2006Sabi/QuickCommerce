namespace QuickCommerceApp.Entity
{
    public class Coupon
    {
        private int _couponId;
        private string _couponCode;
        private decimal _discountAmount;
        private decimal _minCartValue;
        private DateTime _validFrom;
        private DateTime _validTo;
        private bool _isActive;

        public Coupon()
        {
            _couponCode = string.Empty;
        }

        public Coupon(
            int couponId,
            string couponCode,
            decimal discountAmount,
            decimal minCartValue,
            DateTime validFrom,
            DateTime validTo,
            bool isActive)
        {
            _couponId = couponId;
            _couponCode = couponCode;
            _discountAmount = discountAmount;
            _minCartValue = minCartValue;
            _validFrom = validFrom;
            _validTo = validTo;
            _isActive = isActive;
        }

        public int CouponId
        {
            get => _couponId;
            set => _couponId = value;
        }

        public string CouponCode
        {
            get => _couponCode;
            set => _couponCode = value;
        }

        public decimal DiscountAmount
        {
            get => _discountAmount;
            set => _discountAmount = value;
        }

        public decimal MinCartValue
        {
            get => _minCartValue;
            set => _minCartValue = value;
        }

        public DateTime ValidFrom
        {
            get => _validFrom;
            set => _validFrom = value;
        }

        public DateTime ValidTo
        {
            get => _validTo;
            set => _validTo = value;
        }

        public bool IsActive
        {
            get => _isActive;
            set => _isActive = value;
        }
    }
}
