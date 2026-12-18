namespace QuickCommerceApp.Entity
{
    public class OrderItem
    {
        private int _orderItemId;
        private int _orderId;
        private int _productId;
        private int _batchId;
        private int _quantity;
        private decimal _unitPrice;
        private decimal _lineTotal;

        public OrderItem()
        {
        }

        public OrderItem(
            int orderItemId,
            int orderId,
            int productId,
            int batchId,
            int quantity,
            decimal unitPrice,
            decimal lineTotal)
        {
            _orderItemId = orderItemId;
            _orderId = orderId;
            _productId = productId;
            _batchId = batchId;
            _quantity = quantity;
            _unitPrice = unitPrice;
            _lineTotal = lineTotal;
        }

        public int OrderItemId
        {
            get => _orderItemId;
            set => _orderItemId = value;
        }

        public int OrderId
        {
            get => _orderId;
            set => _orderId = value;
        }

        public int ProductId
        {
            get => _productId;
            set => _productId = value;
        }

        public int BatchId
        {
            get => _batchId;
            set => _batchId = value;
        }

        public int Quantity
        {
            get => _quantity;
            set => _quantity = value;
        }

        public decimal UnitPrice
        {
            get => _unitPrice;
            set => _unitPrice = value;
        }

        public decimal LineTotal
        {
            get => _lineTotal;
            set => _lineTotal = value;
        }
    }
}
