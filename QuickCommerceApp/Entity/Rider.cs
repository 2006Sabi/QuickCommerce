namespace QuickCommerceApp.Entity
{
    public class Rider
    {
        private int _riderId;
        private string _fullName;
        private string _phone;
        private string _vehicleNumber;
        private bool _isAvailable;

        public Rider()
        {
            _fullName = string.Empty;
            _phone = string.Empty;
            _vehicleNumber = string.Empty;
        }

        public Rider(int riderId, string fullName, string phone, string vehicleNumber, bool isAvailable)
        {
            _riderId = riderId;
            _fullName = fullName;
            _phone = phone;
            _vehicleNumber = vehicleNumber;
            _isAvailable = isAvailable;
        }

        public int RiderId
        {
            get => _riderId;
            set => _riderId = value;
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

        public string VehicleNumber
        {
            get => _vehicleNumber;
            set => _vehicleNumber = value;
        }

        public bool IsAvailable
        {
            get => _isAvailable;
            set => _isAvailable = value;
        }
    }
}
