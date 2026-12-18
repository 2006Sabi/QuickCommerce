USE Quickecommerce;
GO

INSERT INTO DarkStores (StoreName, City, Address, IsActive) VALUES
(N'BlinkHub Indiranagar', N'Bengaluru', N'12th Main Road, HAL 2nd Stage, Indiranagar', 1),
(N'BlinkHub Koramangala', N'Bengaluru', N'80 Feet Road, 4th Block, Koramangala', 1),
(N'BlinkHub Bandra West', N'Mumbai', N'Hill Road, Near St. Andrews, Bandra West', 1),
(N'BlinkHub Madhapur', N'Hyderabad', N'Ayyappa Society Main Road, Madhapur', 1),
(N'BlinkHub Anna Nagar', N'Chennai', N'2nd Avenue, Near Roundtana, Anna Nagar', 1);

INSERT INTO Products (ProductName, Category, UnitPrice, ReorderLevel) VALUES
(N'Farm Fresh Full Cream Milk 1L', N'Dairy', 68.00, 25),
(N'Artisan Sourdough Bread 400g', N'Bakery', 95.00, 15),
(N'Organic Brown Eggs 6 Pack', N'Dairy', 84.00, 20),
(N'Alphonso Mango Juice 1L', N'Beverages', 140.00, 18),
(N'Greek Yogurt Berry 150g', N'Dairy', 55.00, 30),
(N'Hass Avocado Pack of 2', N'Fresh Produce', 190.00, 12),
(N'Cold Brew Black Coffee 250ml', N'Beverages', 110.00, 20),
(N'Salted Kettle Chips 150g', N'Snacks', 75.00, 25);

INSERT INTO Customers (FullName, Phone, Email, DeliveryAddress) VALUES
(N'Aarav Sharma', N'9876543210', N'aarav.sharma@example.com', N'Flat 402, Oakwood Apartments, Indiranagar, Bengaluru'),
(N'Priya Nair', N'9876543211', N'priya.nair@example.com', N'23, Palm Grove Enclave, Koramangala, Bengaluru'),
(N'Rohan Deshmukh', N'9876543212', N'rohan.deshmukh@example.com', N'B-704, Sea Breeze Towers, Bandra West, Mumbai'),
(N'Sneha Reddy', N'9876543213', N'sneha.reddy@example.com', N'Plot 19, Kavuri Hills, Madhapur, Hyderabad'),
(N'Karthik Subramanian', N'9876543214', N'karthik.s@example.com', N'14, Shanthi Colony, Anna Nagar, Chennai'),
(N'Meera Iyer', N'9876543215', N'meera.iyer@example.com', N'9B, Defence Colony, Indiranagar, Bengaluru');

INSERT INTO Coupons (CouponCode, DiscountAmount, MinCartValue, ValidFrom, ValidTo, IsActive) VALUES
(N'QUICK50', 50.00, 300.00, DATEADD(DAY, -15, CAST(GETDATE() AS DATE)), DATEADD(DAY, 45, CAST(GETDATE() AS DATE)), 1),
(N'FRESH100', 100.00, 600.00, DATEADD(DAY, -10, CAST(GETDATE() AS DATE)), DATEADD(DAY, 60, CAST(GETDATE() AS DATE)), 1),
(N'WELCOME30', 30.00, 150.00, DATEADD(DAY, -30, CAST(GETDATE() AS DATE)), DATEADD(DAY, 90, CAST(GETDATE() AS DATE)), 1),
(N'MEGA150', 150.00, 1000.00, DATEADD(DAY, -5, CAST(GETDATE() AS DATE)), DATEADD(DAY, 30, CAST(GETDATE() AS DATE)), 1),
(N'EXPIRED25', 25.00, 100.00, DATEADD(DAY, -60, CAST(GETDATE() AS DATE)), DATEADD(DAY, -5, CAST(GETDATE() AS DATE)), 1),
(N'INACTIVE40', 40.00, 200.00, DATEADD(DAY, -5, CAST(GETDATE() AS DATE)), DATEADD(DAY, 30, CAST(GETDATE() AS DATE)), 0);

INSERT INTO Riders (FullName, Phone, VehicleNumber, IsAvailable) VALUES
(N'Vikram Singh', N'9900112201', N'KA-03-EV-1101', 1),
(N'Manoj Kumar', N'9900112202', N'KA-01-EV-2202', 0),
(N'Suresh Patil', N'9900112203', N'MH-02-EV-3303', 1),
(N'Ramesh Babu', N'9900112204', N'TS-07-EV-4404', 0),
(N'Arjun Velan', N'9900112205', N'TN-02-EV-5505', 1),
(N'Deepak Verma', N'9900112206', N'KA-03-EV-6606', 1);

INSERT INTO StockBatches (StoreId, ProductId, QuantityAvailable, UnitCost, ExpiryDate, ReceivedDate) VALUES
(1, 1, 18, 48.00, DATEADD(DAY, 2, CAST(GETDATE() AS DATE)), DATEADD(DAY, -4, CAST(GETDATE() AS DATE))),
(1, 1, 35, 49.00, DATEADD(DAY, 6, CAST(GETDATE() AS DATE)), DATEADD(DAY, -1, CAST(GETDATE() AS DATE))),
(1, 2, 10, 62.00, DATEADD(DAY, 3, CAST(GETDATE() AS DATE)), DATEADD(DAY, -1, CAST(GETDATE() AS DATE))),
(1, 2, 12, 60.00, DATEADD(DAY, -2, CAST(GETDATE() AS DATE)), DATEADD(DAY, -7, CAST(GETDATE() AS DATE))),
(1, 3, 25, 58.00, DATEADD(DAY, 5, CAST(GETDATE() AS DATE)), DATEADD(DAY, -2, CAST(GETDATE() AS DATE))),
(1, 3, 30, 59.00, DATEADD(DAY, 12, CAST(GETDATE() AS DATE)), CAST(GETDATE() AS DATE)),
(1, 4, 22, 95.00, DATEADD(DAY, 90, CAST(GETDATE() AS DATE)), DATEADD(DAY, -10, CAST(GETDATE() AS DATE))),
(1, 5, 14, 36.00, DATEADD(DAY, 4, CAST(GETDATE() AS DATE)), DATEADD(DAY, -2, CAST(GETDATE() AS DATE))),
(1, 5, 8, 35.00, DATEADD(DAY, -1, CAST(GETDATE() AS DATE)), DATEADD(DAY, -9, CAST(GETDATE() AS DATE))),
(1, 6, 16, 130.00, DATEADD(DAY, 5, CAST(GETDATE() AS DATE)), DATEADD(DAY, -1, CAST(GETDATE() AS DATE))),
(1, 7, 28, 70.00, DATEADD(DAY, 45, CAST(GETDATE() AS DATE)), DATEADD(DAY, -5, CAST(GETDATE() AS DATE))),
(1, 8, 40, 48.00, DATEADD(DAY, 120, CAST(GETDATE() AS DATE)), DATEADD(DAY, -8, CAST(GETDATE() AS DATE))),
(2, 1, 12, 48.00, DATEADD(DAY, 3, CAST(GETDATE() AS DATE)), DATEADD(DAY, -2, CAST(GETDATE() AS DATE))),
(2, 2, 20, 62.00, DATEADD(DAY, 4, CAST(GETDATE() AS DATE)), DATEADD(DAY, -1, CAST(GETDATE() AS DATE))),
(2, 3, 15, 58.00, DATEADD(DAY, 7, CAST(GETDATE() AS DATE)), DATEADD(DAY, -2, CAST(GETDATE() AS DATE))),
(2, 5, 36, 36.00, DATEADD(DAY, 8, CAST(GETDATE() AS DATE)), DATEADD(DAY, -1, CAST(GETDATE() AS DATE))),
(2, 6, 6, 132.00, DATEADD(DAY, 3, CAST(GETDATE() AS DATE)), DATEADD(DAY, -2, CAST(GETDATE() AS DATE))),
(2, 7, 10, 72.00, DATEADD(DAY, -3, CAST(GETDATE() AS DATE)), DATEADD(DAY, -20, CAST(GETDATE() AS DATE))),
(3, 1, 40, 50.00, DATEADD(DAY, 5, CAST(GETDATE() AS DATE)), DATEADD(DAY, -1, CAST(GETDATE() AS DATE))),
(3, 4, 14, 96.00, DATEADD(DAY, 60, CAST(GETDATE() AS DATE)), DATEADD(DAY, -5, CAST(GETDATE() AS DATE))),
(3, 7, 30, 70.00, DATEADD(DAY, 30, CAST(GETDATE() AS DATE)), DATEADD(DAY, -3, CAST(GETDATE() AS DATE))),
(4, 3, 24, 57.00, DATEADD(DAY, 9, CAST(GETDATE() AS DATE)), DATEADD(DAY, -1, CAST(GETDATE() AS DATE))),
(4, 8, 15, 49.00, DATEADD(DAY, 100, CAST(GETDATE() AS DATE)), DATEADD(DAY, -4, CAST(GETDATE() AS DATE))),
(5, 1, 30, 48.50, DATEADD(DAY, 6, CAST(GETDATE() AS DATE)), DATEADD(DAY, -1, CAST(GETDATE() AS DATE))),
(5, 5, 22, 35.50, DATEADD(DAY, 7, CAST(GETDATE() AS DATE)), DATEADD(DAY, -1, CAST(GETDATE() AS DATE)));

INSERT INTO Orders (CustomerId, StoreId, RiderId, CouponId, OrderDate, Status, SubTotal, DiscountAmount, DeliveryFee, GrandTotal) VALUES
(1, 1, 1, 1, DATEADD(DAY, -12, GETDATE()), N'Delivered', 341.00, 50.00, 25.00, 316.00),
(2, 2, 2, NULL, DATEADD(DAY, -10, GETDATE()), N'Delivered', 285.00, 0.00, 25.00, 310.00),
(3, 3, 3, 2, DATEADD(DAY, -9, GETDATE()), N'Delivered', 620.00, 100.00, 0.00, 520.00),
(4, 4, 4, 3, DATEADD(DAY, -8, GETDATE()), N'Delivered', 318.00, 30.00, 25.00, 313.00),
(5, 5, 5, NULL, DATEADD(DAY, -7, GETDATE()), N'Delivered', 246.00, 0.00, 25.00, 271.00),
(6, 1, 6, 1, DATEADD(DAY, -6, GETDATE()), N'Delivered', 415.00, 50.00, 25.00, 390.00),
(1, 1, 1, NULL, DATEADD(DAY, -5, GETDATE()), N'Delivered', 278.00, 0.00, 25.00, 303.00),
(2, 2, NULL, 3, DATEADD(DAY, -4, GETDATE()), N'Cancelled', 190.00, 30.00, 25.00, 185.00),
(3, 3, NULL, NULL, DATEADD(DAY, -3, GETDATE()), N'Cancelled', 220.00, 0.00, 25.00, 245.00),
(4, 4, 4, 3, DATEADD(DAY, -1, GETDATE()), N'OutForDelivery', 243.00, 30.00, 25.00, 238.00),
(2, 2, 2, 1, DATEADD(HOUR, -6, GETDATE()), N'OutForDelivery', 356.00, 50.00, 25.00, 331.00),
(5, 5, NULL, NULL, DATEADD(HOUR, -3, GETDATE()), N'Packed', 246.00, 0.00, 25.00, 271.00),
(6, 1, NULL, 1, DATEADD(HOUR, -2, GETDATE()), N'Packed', 344.00, 50.00, 25.00, 319.00),
(1, 1, NULL, NULL, DATEADD(MINUTE, -45, GETDATE()), N'Placed', 246.00, 0.00, 25.00, 271.00),
(3, 3, NULL, 2, DATEADD(MINUTE, -15, GETDATE()), N'Placed', 640.00, 100.00, 0.00, 540.00),
(1, 1, NULL, 3, DATEADD(MINUTE, -5, GETDATE()), N'Placed', 185.00, 30.00, 25.00, 180.00);

INSERT INTO OrderItems (OrderId, ProductId, BatchId, Quantity, UnitPrice, LineTotal) VALUES
(1, 1, 1, 2, 68.00, 136.00),
(1, 2, 3, 1, 95.00, 95.00),
(1, 5, 8, 2, 55.00, 110.00),
(2, 2, 14, 3, 95.00, 285.00),
(3, 1, 19, 5, 68.00, 340.00),
(3, 4, 20, 2, 140.00, 280.00),
(4, 3, 22, 2, 84.00, 168.00),
(4, 8, 23, 2, 75.00, 150.00),
(5, 1, 24, 2, 68.00, 136.00),
(5, 5, 25, 2, 55.00, 110.00),
(6, 6, 10, 1, 190.00, 190.00),
(6, 8, 12, 3, 75.00, 225.00),
(7, 3, 5, 2, 84.00, 168.00),
(7, 7, 11, 1, 110.00, 110.00),
(8, 6, 17, 1, 190.00, 190.00),
(9, 7, 21, 2, 110.00, 220.00),
(10, 3, 22, 2, 84.00, 168.00),
(10, 8, 23, 1, 75.00, 75.00),
(11, 1, 13, 2, 68.00, 136.00),
(11, 5, 16, 4, 55.00, 220.00),
(12, 1, 24, 2, 68.00, 136.00),
(12, 5, 25, 2, 55.00, 110.00),
(13, 1, 1, 2, 68.00, 136.00),
(13, 4, 7, 1, 140.00, 140.00),
(13, 1, 2, 1, 68.00, 68.00),
(14, 1, 2, 2, 68.00, 136.00),
(14, 5, 8, 2, 55.00, 110.00),
(15, 4, 20, 3, 140.00, 420.00),
(15, 7, 21, 2, 110.00, 220.00),
(16, 7, 11, 1, 110.00, 110.00),
(16, 8, 12, 1, 75.00, 75.00);
GO
