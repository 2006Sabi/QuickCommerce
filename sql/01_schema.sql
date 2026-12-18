IF DB_ID(N'Quickecommerce') IS NULL
BEGIN
    CREATE DATABASE Quickecommerce;
END
GO

USE Quickecommerce;
GO

CREATE TABLE DarkStores (
    StoreId INT IDENTITY(1,1) PRIMARY KEY,
    StoreName NVARCHAR(100) NOT NULL,
    City NVARCHAR(80) NOT NULL,
    Address NVARCHAR(255) NOT NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    CONSTRAINT uq_darkstores_name_city UNIQUE (StoreName, City)
);

CREATE TABLE Products (
    ProductId INT IDENTITY(1,1) PRIMARY KEY,
    ProductName NVARCHAR(120) NOT NULL,
    Category NVARCHAR(80) NOT NULL,
    UnitPrice DECIMAL(10,2) NOT NULL,
    ReorderLevel INT NOT NULL,
    CONSTRAINT uq_products_name UNIQUE (ProductName),
    CONSTRAINT chk_products_price CHECK (UnitPrice >= 0.00),
    CONSTRAINT chk_products_reorder CHECK (ReorderLevel >= 0)
);

CREATE TABLE StockBatches (
    BatchId INT IDENTITY(1,1) PRIMARY KEY,
    StoreId INT NOT NULL,
    ProductId INT NOT NULL,
    QuantityAvailable INT NOT NULL,
    UnitCost DECIMAL(10,2) NOT NULL,
    ExpiryDate DATE NOT NULL,
    ReceivedDate DATE NOT NULL,
    CONSTRAINT fk_stockbatches_store FOREIGN KEY (StoreId) REFERENCES DarkStores(StoreId),
    CONSTRAINT fk_stockbatches_product FOREIGN KEY (ProductId) REFERENCES Products(ProductId),
    CONSTRAINT chk_stockbatches_qty CHECK (QuantityAvailable >= 0),
    CONSTRAINT chk_stockbatches_cost CHECK (UnitCost >= 0.00)
);

CREATE TABLE Customers (
    CustomerId INT IDENTITY(1,1) PRIMARY KEY,
    FullName NVARCHAR(120) NOT NULL,
    Phone NVARCHAR(20) NOT NULL,
    Email NVARCHAR(150) NOT NULL,
    DeliveryAddress NVARCHAR(255) NOT NULL,
    CONSTRAINT uq_customers_phone UNIQUE (Phone),
    CONSTRAINT uq_customers_email UNIQUE (Email)
);

CREATE TABLE Coupons (
    CouponId INT IDENTITY(1,1) PRIMARY KEY,
    CouponCode NVARCHAR(40) NOT NULL,
    DiscountAmount DECIMAL(10,2) NOT NULL,
    MinCartValue DECIMAL(10,2) NOT NULL,
    ValidFrom DATE NOT NULL,
    ValidTo DATE NOT NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    CONSTRAINT uq_coupons_code UNIQUE (CouponCode),
    CONSTRAINT chk_coupons_discount CHECK (DiscountAmount >= 0.00),
    CONSTRAINT chk_coupons_mincart CHECK (MinCartValue >= 0.00)
);

CREATE TABLE Riders (
    RiderId INT IDENTITY(1,1) PRIMARY KEY,
    FullName NVARCHAR(120) NOT NULL,
    Phone NVARCHAR(20) NOT NULL,
    VehicleNumber NVARCHAR(30) NOT NULL,
    IsAvailable BIT NOT NULL DEFAULT 1,
    CONSTRAINT uq_riders_phone UNIQUE (Phone),
    CONSTRAINT uq_riders_vehicle UNIQUE (VehicleNumber)
);

CREATE TABLE Orders (
    OrderId INT IDENTITY(1,1) PRIMARY KEY,
    CustomerId INT NOT NULL,
    StoreId INT NOT NULL,
    RiderId INT NULL,
    CouponId INT NULL,
    OrderDate DATETIME2 NOT NULL DEFAULT GETDATE(),
    Status NVARCHAR(20) NOT NULL DEFAULT 'Placed',
    SubTotal DECIMAL(10,2) NOT NULL,
    DiscountAmount DECIMAL(10,2) NOT NULL DEFAULT 0.00,
    DeliveryFee DECIMAL(10,2) NOT NULL DEFAULT 0.00,
    GrandTotal DECIMAL(10,2) NOT NULL,
    CONSTRAINT fk_orders_customer FOREIGN KEY (CustomerId) REFERENCES Customers(CustomerId),
    CONSTRAINT fk_orders_store FOREIGN KEY (StoreId) REFERENCES DarkStores(StoreId),
    CONSTRAINT fk_orders_rider FOREIGN KEY (RiderId) REFERENCES Riders(RiderId),
    CONSTRAINT fk_orders_coupon FOREIGN KEY (CouponId) REFERENCES Coupons(CouponId),
    CONSTRAINT chk_orders_status CHECK (Status IN ('Placed','Packed','OutForDelivery','Delivered','Cancelled')),
    CONSTRAINT chk_orders_subtotal CHECK (SubTotal >= 0.00),
    CONSTRAINT chk_orders_discount CHECK (DiscountAmount >= 0.00),
    CONSTRAINT chk_orders_delivery CHECK (DeliveryFee >= 0.00),
    CONSTRAINT chk_orders_grandtotal CHECK (GrandTotal >= 0.00)
);

CREATE TABLE OrderItems (
    OrderItemId INT IDENTITY(1,1) PRIMARY KEY,
    OrderId INT NOT NULL,
    ProductId INT NOT NULL,
    BatchId INT NOT NULL,
    Quantity INT NOT NULL,
    UnitPrice DECIMAL(10,2) NOT NULL,
    LineTotal DECIMAL(10,2) NOT NULL,
    CONSTRAINT fk_orderitems_order FOREIGN KEY (OrderId) REFERENCES Orders(OrderId),
    CONSTRAINT fk_orderitems_product FOREIGN KEY (ProductId) REFERENCES Products(ProductId),
    CONSTRAINT fk_orderitems_batch FOREIGN KEY (BatchId) REFERENCES StockBatches(BatchId),
    CONSTRAINT chk_orderitems_qty CHECK (Quantity > 0),
    CONSTRAINT chk_orderitems_unitprice CHECK (UnitPrice >= 0.00),
    CONSTRAINT chk_orderitems_linetotal CHECK (LineTotal >= 0.00)
);
GO

CREATE OR ALTER VIEW vw_StoreInventorySummary AS
SELECT
    ds.StoreId,
    ds.StoreName,
    ds.City,
    p.ProductId,
    p.ProductName,
    p.Category,
    p.UnitPrice,
    p.ReorderLevel,
    COALESCE(SUM(CASE WHEN sb.ExpiryDate > CAST(GETDATE() AS DATE) THEN sb.QuantityAvailable ELSE 0 END), 0) AS ValidStockQuantity,
    COALESCE(SUM(CASE WHEN sb.ExpiryDate <= CAST(GETDATE() AS DATE) THEN sb.QuantityAvailable ELSE 0 END), 0) AS ExpiredStockQuantity,
    COALESCE(SUM(CASE WHEN sb.ExpiryDate <= CAST(GETDATE() AS DATE) THEN sb.QuantityAvailable * sb.UnitCost ELSE 0.00 END), 0.00) AS ExpiredStockValue
FROM DarkStores ds
INNER JOIN StockBatches sb ON ds.StoreId = sb.StoreId
INNER JOIN Products p ON sb.ProductId = p.ProductId
GROUP BY
    ds.StoreId,
    ds.StoreName,
    ds.City,
    p.ProductId,
    p.ProductName,
    p.Category,
    p.UnitPrice,
    p.ReorderLevel;
GO
