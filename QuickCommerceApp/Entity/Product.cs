namespace QuickCommerceApp.Entity
{
    public class Product
    {
        private int _productId;
        private string _productName;
        private string _category;
        private decimal _unitPrice;
        private int _reorderLevel;

        public Product()
        {
            _productName = string.Empty;
            _category = string.Empty;
        }

        public Product(int productId, string productName, string category, decimal unitPrice, int reorderLevel)
        {
            _productId = productId;
            _productName = productName;
            _category = category;
            _unitPrice = unitPrice;
            _reorderLevel = reorderLevel;
        }

        public int ProductId
        {
            get => _productId;
            set => _productId = value;
        }

        public string ProductName
        {
            get => _productName;
            set => _productName = value;
        }

        public string Category
        {
            get => _category;
            set => _category = value;
        }

        public decimal UnitPrice
        {
            get => _unitPrice;
            set => _unitPrice = value;
        }

        public int ReorderLevel
        {
            get => _reorderLevel;
            set => _reorderLevel = value;
        }
    }
}
