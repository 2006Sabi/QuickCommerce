namespace QuickCommerceApp.Entity
{
    public class DarkStore
    {
        private int _storeId;
        private string _storeName;
        private string _city;
        private string _address;
        private bool _isActive;

        public DarkStore()
        {
            _storeName = string.Empty;
            _city = string.Empty;
            _address = string.Empty;
        }

        public DarkStore(int storeId, string storeName, string city, string address, bool isActive)
        {
            _storeId = storeId;
            _storeName = storeName;
            _city = city;
            _address = address;
            _isActive = isActive;
        }

        public int StoreId
        {
            get => _storeId;
            set => _storeId = value;
        }

        public string StoreName
        {
            get => _storeName;
            set => _storeName = value;
        }

        public string City
        {
            get => _city;
            set => _city = value;
        }

        public string Address
        {
            get => _address;
            set => _address = value;
        }

        public bool IsActive
        {
            get => _isActive;
            set => _isActive = value;
        }
    }
}
