namespace QuickCommerceApp.Entity
{
    public class StockBatch
    {
        private int _batchId;
        private int _storeId;
        private int _productId;
        private int _quantityAvailable;
        private decimal _unitCost;
        private DateTime _expiryDate;
        private DateTime _receivedDate;

        public StockBatch()
        {
        }

        public StockBatch(
            int batchId,
            int storeId,
            int productId,
            int quantityAvailable,
            decimal unitCost,
            DateTime expiryDate,
            DateTime receivedDate)
        {
            _batchId = batchId;
            _storeId = storeId;
            _productId = productId;
            _quantityAvailable = quantityAvailable;
            _unitCost = unitCost;
            _expiryDate = expiryDate;
            _receivedDate = receivedDate;
        }

        public int BatchId
        {
            get => _batchId;
            set => _batchId = value;
        }

        public int StoreId
        {
            get => _storeId;
            set => _storeId = value;
        }

        public int ProductId
        {
            get => _productId;
            set => _productId = value;
        }

        public int QuantityAvailable
        {
            get => _quantityAvailable;
            set => _quantityAvailable = value;
        }

        public decimal UnitCost
        {
            get => _unitCost;
            set => _unitCost = value;
        }

        public DateTime ExpiryDate
        {
            get => _expiryDate;
            set => _expiryDate = value;
        }

        public DateTime ReceivedDate
        {
            get => _receivedDate;
            set => _receivedDate = value;
        }
    }
}
