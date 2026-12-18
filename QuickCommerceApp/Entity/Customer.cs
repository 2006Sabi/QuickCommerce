namespace QuickCommerceApp.Entity
{
    public class Customer
    {
        private int _customerId;
        private string _fullName;
        private string _phone;
        private string _email;
        private string _deliveryAddress;

        public Customer()
        {
            _fullName = string.Empty;
            _phone = string.Empty;
            _email = string.Empty;
            _deliveryAddress = string.Empty;
        }

        public Customer(int customerId, string fullName, string phone, string email, string deliveryAddress)
        {
            _customerId = customerId;
            _fullName = fullName;
            _phone = phone;
            _email = email;
            _deliveryAddress = deliveryAddress;
        }

        public int CustomerId
        {
            get => _customerId;
            set => _customerId = value;
        }

        public string FullName
        {
            get => _fullName;
            set => _fullName = value;
        }

        public string Phone
        {
            get => _phone;
            set => _phone = value;
        }

        public string Email
        {
            get => _email;
            set => _email = value;
        }

        public string DeliveryAddress
        {
            get => _deliveryAddress;
            set => _deliveryAddress = value;
        }
    }
}
