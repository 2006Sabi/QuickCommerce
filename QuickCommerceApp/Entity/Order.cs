namespace QuickCommerceApp.Entity
{
    public class Order
    {
        private int _orderId;
        private int _customerId;
        private int _storeId;
        private int? _riderId;
        private int? _couponId;
        private DateTime _orderDate;
        private string _status;
        private decimal _subTotal;
        private decimal _discountAmount;
        private decimal _deliveryFee;
        private decimal _grandTotal;

        public Order()
        {
            _status = "Placed";
        }

        public Order(
            int orderId,
            int customerId,
            int storeId,
            int? riderId,
            int? couponId,
            DateTime orderDate,
            string status,
            decimal subTotal,
            decimal discountAmount,
            decimal deliveryFee,
            decimal grandTotal)
        {
            _orderId = orderId;
            _customerId = customerId;
            _storeId = storeId;
            _riderId = riderId;
            _couponId = couponId;
            _orderDate = orderDate;
            _status = status;
            _subTotal = subTotal;
            _discountAmount = discountAmount;
            _deliveryFee = deliveryFee;
            _grandTotal = grandTotal;
        }

        public int OrderId
        {
            get => _orderId;
            set => _orderId = value;
        }

        public int CustomerId
        {
            get => _customerId;
            set => _customerId = value;
        }

        public int StoreId
        {
            get => _storeId;
            set => _storeId = value;
        }

        public int? RiderId
        {
            get => _riderId;
            set => _riderId = value;
        }

        public int? CouponId
        {
            get => _couponId;
            set => _couponId = value;
        }

        public DateTime OrderDate
        {
            get => _orderDate;
            set => _orderDate = value;
        }

        public string Status
        {
            get => _status;
            set => _status = value;
        }

        public decimal SubTotal
        {
            get => _subTotal;
            set => _subTotal = value;
        }

        public decimal DiscountAmount
        {
            get => _discountAmount;
            set => _discountAmount = value;
        }

        public decimal DeliveryFee
        {
            get => _deliveryFee;
            set => _deliveryFee = value;
        }

        public decimal GrandTotal
        {
            get => _grandTotal;
            set => _grandTotal = value;
        }
    }
}
