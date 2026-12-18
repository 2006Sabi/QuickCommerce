# Quick-Commerce Dark Store Inventory and Fulfilment — Technical Project Report

## 1. Problem Statement & Domain Overview

### 1.1 Industry Problem
Hyper-local quick-commerce platforms promise 10-to-20-minute delivery from neighborhood **dark stores** (micro-fulfilment hubs). Because dark stores stock high-turnover perishable groceries (dairy, bakery, fresh produce, beverages) across multiple incoming supplier deliveries, naive inventory systems suffer from four critical operational failures:
1. **Inaccurate Stock Counts & Overselling:** Concurrent customer orders deduct from stale or un-locked inventory totals, confirming orders that cannot be picked.
2. **Expired Perishables Shipped to Customers:** Without batch-level expiry tracking and **First-Expired, First-Out (FEFO)** picking, older batches spoil in bins while newer batches are dispatched—or expired items are accidentally fulfilled.
3. **Broken Order & Rider Tracking:** Orders lack deterministic state transitions and atomic rider assignment/release, leading to stranded deliveries or double-booked riders.
4. **Blind Replenishment:** Store managers lack visibility into low-stock deficits combined with recent sales velocity (`FR5`) and financial loss from expired inventory (`R2`).

### 1.2 Domain Actors

| Actor | Role in System | Primary Interactions |
| --- | --- | --- |
| **Customer** | End buyer ordering groceries from a local dark store | Places orders with multi-item carts and optional promo coupons (`FR2`); cancels un-dispatched orders (`FR4`). |
| **Store Manager** | Dark store operations lead overseeing inventory & fulfilment | Registers dark stores, products, and incoming stock batches (`FR1`); packs orders (`FR3`); reviews restock suggestions (`FR5`) and `R1`–`R3` reports. |
| **Rider** | Last-mile delivery partner attached to dark store fulfilment | Automatically claimed when an order moves to `OutForDelivery` and released back to `IsAvailable = 1` when `Delivered` (`FR3`). |

### 1.3 Learning Outcomes Demonstrated
- **Normalized Relational Design (3NF):** 8 tables with surrogate keys, foreign keys, `UNIQUE` indexes, `CHECK` constraints, and an aggregated SQL view (`vw_StoreInventorySummary`).
- **Layered C# / .NET 8 Architecture:** Clean separation across `Entity`, `Exceptions`, `Util`, `Dao`, and `Main`.
- **Transactional ADO.NET (`Microsoft.Data.SqlClient`):** Parameterized queries, explicit `SqlTransaction` commit/rollback boundaries, and row-level `UPDLOCK, ROWLOCK` hints.
- **Automated Quality Assurance:** 25 NUnit 4 integration tests with isolated `TearDown` cleanup achieving **98.9% line coverage** and **96% branch coverage**.

---

## 2. Requirements Specification

### 2.1 Functional Requirements (`FR1`–`FR5` & `R1`–`R3`)

| Requirement | Description | Implementation Location |
| --- | --- | --- |
| **FR1: Catalog & Multi-Batch Inventory Management** | View and add dark stores, products, and incoming stock batches; reject non-positive quantities, negative costs/prices, or already-expired incoming batches (`ExpiryDate <= Today`). | `DarkStoreServiceImpl`: `GetAllDarkStores`, `GetAllProducts`, `GetAllStockBatches`, `GetStockBatchViews`, `AddDarkStore`, `AddProduct`, `AddStockBatch`; `MainModule` Options `1`–`4` |
| **FR2: Order Placement with FEFO & Coupon Validation** | Validate customer and active store; consolidate duplicate product lines; allocate non-expired batches in FEFO order (`ExpiryDate ASC, BatchId ASC`); validate active coupon date window and `MinCartValue`; compute exact `decimal` totals (`SubTotal`, `DiscountAmount`, `DeliveryFee`, `GrandTotal`); persist `Orders` and `OrderItems` atomically. | `DarkStoreServiceImpl.PlaceOrder`, `GetOrderItemsByOrderId`, `GetValidFefoBatches`, `ValidateAndResolveCoupon`; `MainModule` Option `5` |
| **FR3: Order Lifecycle & Rider Assignment** | Enforce strict forward transitions (`Placed -> Packed -> OutForDelivery -> Delivered`); atomically claim the lowest-ID available rider on `OutForDelivery` (`IsAvailable = 1 -> 0`) and release the rider on `Delivered` (`IsAvailable = 1`). | `DarkStoreServiceImpl.UpdateOrderStatus`, `ClaimNextAvailableRider`, `ReleaseRider`, `GetAllRiders`, `GetAllOrders`; `MainModule` Options `6` & `10` |
| **FR4: Order Cancellation & Stock Restoration** | Allow cancellation only when `Status` is `Placed` or `Packed`; restore every `OrderItems.Quantity` back to its original `StockBatches.BatchId` and update `Status = 'Cancelled'` inside a single transaction. | `DarkStoreServiceImpl.CancelOrder`; `MainModule` Option `7` |
| **FR5: Sales-Driven Restock Suggestions** | Query `vw_StoreInventorySummary` for store-product pairs where `ValidStockQuantity < ReorderLevel`, join 30-day non-cancelled order sales, compute `AvgDailySales`, and project a 7-day buffer reorder quantity. | `DarkStoreServiceImpl.GetRestockSuggestions`; `MainModule` Option `8` |
| **R1–R3: Operational Reporting** | **R1:** Low-stock products (`ValidStockQuantity < ReorderLevel`) and deficit.<br>**R2:** Expired stock units and cost value (`QuantityAvailable * UnitCost`).<br>**R3:** Best-selling products per store excluding `Cancelled` orders. | `DarkStoreServiceImpl`: `GetLowStockReport`, `GetExpiredStockReport`, `GetBestSellingProductsReport`; `sql/03_reports.sql`; `MainModule` Option `9` |

### 2.2 Non-Functional Requirements (NFR)

| Category | Requirement & Concrete Implementation |
| --- | --- |
| **Performance & Concurrency** | All SQL statements run with parameterized `SqlCommand` plans and a configurable `CommandTimeoutSeconds = 30` read via `DbPropertyReader.GetCommandTimeoutSeconds()`. Concurrent stock deduction (`GetValidFefoBatches`), order updates (`GetOrderByIdForUpdate`), and rider dispatch (`ClaimNextAvailableRider`) acquire `WITH (UPDLOCK, ROWLOCK)` row locks to prevent race conditions and overselling. |
| **Security** | Zero string concatenation of user inputs in SQL: every parameter is bound via `cmd.Parameters.AddWithValue(...)`. Connection strings and timeouts are externalized in `appsettings.json` rather than hardcoded in C# classes. |
| **Reliability & Atomicity** | `PlaceOrder`, `UpdateOrderStatus`, and `CancelOrder` execute inside `SqlTransaction` blocks with explicit `tx.Commit()` and `catch { tx.Rollback(); throw; }`. `MainModule` wraps menu execution in `try/catch` blocks handling `QuickCommerceException` and general `Exception` without crashing, backed by validated console input readers. |
| **Maintainability** | Strict 5-layer namespace separation (`Entity`, `Exceptions`, `Util`, `Dao`, `Main`), `IDarkStoreService` interface abstraction, consistent `PascalCase` public APIs, C# `decimal` paired with SQL `DECIMAL(10,2)` for all monetary values, and reusable private helpers (`CreateCommand`, `MapOrder`, typed `SqlDataReader` getters). |
| **Testability** | 25 automated NUnit 4 integration tests inherit from `TestDataHelper`, creating unique GUID-suffixed stores, products, batches, and coupons per test and executing reverse-FK cleanup + rider availability restoration in `[TearDown]`. Line coverage stands at **98.9%**, branch coverage at **96%**, and method coverage at **99.5%**. |

---

## 3. Database Architecture (`Quickecommerce` on SQL Server)

The relational schema is defined in [`sql/01_schema.sql`](../sql/01_schema.sql), seeded by [`sql/02_seed_data.sql`](../sql/02_seed_data.sql), and documented visually in [`docs/ER_Diagram.md`](ER_Diagram.md). All 8 tables satisfy Third Normal Form (3NF): every non-key attribute depends solely on its primary key with no transitive or partial dependencies.

### 3.1 Normalized Schema Summary (8 Tables)

| # | Table | Primary Key | Foreign Keys | Constraints (`UNIQUE`, `CHECK`, `NOT NULL`, `DEFAULT`) | Seeded Rows |
| --- | --- | --- | --- | --- | --- |
| 1 | `DarkStores` | `StoreId` (`IDENTITY(1,1)`) | — | `StoreName NVARCHAR(100) NOT NULL`, `City NVARCHAR(80) NOT NULL`, `Address NVARCHAR(255) NOT NULL`, `IsActive BIT NOT NULL DEFAULT 1`, `uq_darkstores_name_city UNIQUE (StoreName, City)` | **5** |
| 2 | `Products` | `ProductId` (`IDENTITY(1,1)`) | — | `ProductName NVARCHAR(120) NOT NULL`, `Category NVARCHAR(80) NOT NULL`, `UnitPrice DECIMAL(10,2) NOT NULL`, `ReorderLevel INT NOT NULL`, `uq_products_name UNIQUE (ProductName)`, `chk_products_price (UnitPrice >= 0.00)`, `chk_products_reorder (ReorderLevel >= 0)` | **8** |
| 3 | `StockBatches` | `BatchId` (`IDENTITY(1,1)`) | `StoreId -> DarkStores(StoreId)`, `ProductId -> Products(ProductId)` | `QuantityAvailable INT NOT NULL`, `UnitCost DECIMAL(10,2) NOT NULL`, `ExpiryDate DATE NOT NULL`, `ReceivedDate DATE NOT NULL`, `chk_stockbatches_qty (QuantityAvailable >= 0)`, `chk_stockbatches_cost (UnitCost >= 0.00)` | **25** *(22 valid, 3 expired)* |
| 4 | `Customers` | `CustomerId` (`IDENTITY(1,1)`) | — | `FullName NVARCHAR(120) NOT NULL`, `Phone NVARCHAR(20) NOT NULL`, `Email NVARCHAR(150) NOT NULL`, `DeliveryAddress NVARCHAR(255) NOT NULL`, `uq_customers_phone UNIQUE (Phone)`, `uq_customers_email UNIQUE (Email)` | **6** |
| 5 | `Coupons` | `CouponId` (`IDENTITY(1,1)`) | — | `CouponCode NVARCHAR(40) NOT NULL`, `DiscountAmount DECIMAL(10,2) NOT NULL`, `MinCartValue DECIMAL(10,2) NOT NULL`, `ValidFrom DATE NOT NULL`, `ValidTo DATE NOT NULL`, `IsActive BIT NOT NULL DEFAULT 1`, `uq_coupons_code UNIQUE (CouponCode)`, `chk_coupons_discount (>= 0.00)`, `chk_coupons_mincart (>= 0.00)` | **6** *(4 active, 1 expired, 1 inactive)* |
| 6 | `Riders` | `RiderId` (`IDENTITY(1,1)`) | — | `FullName NVARCHAR(120) NOT NULL`, `Phone NVARCHAR(20) NOT NULL`, `VehicleNumber NVARCHAR(30) NOT NULL`, `IsAvailable BIT NOT NULL DEFAULT 1`, `uq_riders_phone UNIQUE (Phone)`, `uq_riders_vehicle UNIQUE (VehicleNumber)` | **6** *(4 available, 2 busy)* |
| 7 | `Orders` | `OrderId` (`IDENTITY(1,1)`) | `CustomerId -> Customers`, `StoreId -> DarkStores`, `RiderId -> Riders` (`NULL`), `CouponId -> Coupons` (`NULL`) | `OrderDate DATETIME2 NOT NULL DEFAULT GETDATE()`, `Status NVARCHAR(20) NOT NULL DEFAULT 'Placed'`, `chk_orders_status IN ('Placed','Packed','OutForDelivery','Delivered','Cancelled')`, monetary `NOT NULL` + `>= 0.00` checks on `SubTotal`, `DiscountAmount`, `DeliveryFee`, `GrandTotal` | **16** *(7 Delivered, 2 Cancelled, 2 OutForDelivery, 2 Packed, 3 Placed)* |
| 8 | `OrderItems` | `OrderItemId` (`IDENTITY(1,1)`) | `OrderId -> Orders`, `ProductId -> Products`, `BatchId -> StockBatches` | `Quantity INT NOT NULL`, `UnitPrice DECIMAL(10,2) NOT NULL`, `LineTotal DECIMAL(10,2) NOT NULL`, `chk_orderitems_qty (Quantity > 0)`, `chk_orderitems_unitprice (>= 0.00)`, `chk_orderitems_linetotal (>= 0.00)` | **31** |

### 3.2 Entity Relationships
- **One-to-Many (`1:N`):**
  - `DarkStores (1) -> StockBatches (N)` (`holds` inventory batches)
  - `Products (1) -> StockBatches (N)` (`stocked as` batches)
  - `DarkStores (1) -> Orders (N)` (`fulfils` orders)
  - `Customers (1) -> Orders (N)` (`places` orders)
  - `Riders (0..1) -> Orders (N)` (`assigned to` orders once `OutForDelivery`)
  - `Coupons (0..1) -> Orders (N)` (`applied to` orders when provided)
- **Many-to-Many (`M:N`) via `OrderItems` Junction Table:**
  - `Orders` and `Products` / `StockBatches` resolve through `OrderItems` (`Orders (1) -> OrderItems (1..N)`, `Products (1) -> OrderItems (N)`, `StockBatches (1) -> OrderItems (N)`). Linking each `OrderItem` to a specific `BatchId` enables deterministic FEFO auditability and exact batch-level stock restoration upon `CancelOrder`.

### 3.3 SQL View & Reporting Queries (`sql/01_schema.sql` & `sql/03_reports.sql`)
- **`vw_StoreInventorySummary`:** Joins `DarkStores`, `StockBatches`, and `Products` grouped by store and product, computing:
  - `ValidStockQuantity`: `COALESCE(SUM(CASE WHEN sb.ExpiryDate > CAST(GETDATE() AS DATE) THEN sb.QuantityAvailable ELSE 0 END), 0)`
  - `ExpiredStockQuantity`: `COALESCE(SUM(CASE WHEN sb.ExpiryDate <= CAST(GETDATE() AS DATE) THEN sb.QuantityAvailable ELSE 0 END), 0)`
  - `ExpiredStockValue`: `COALESCE(SUM(CASE WHEN sb.ExpiryDate <= CAST(GETDATE() AS DATE) THEN sb.QuantityAvailable * sb.UnitCost ELSE 0.00 END), 0.00)`
- **`R1` (Low-Stock Products per Store):** Filters store-product groups using `HAVING ValidStockQuantity < p.ReorderLevel`, returning `DeficitQuantity = p.ReorderLevel - ValidStockQuantity`, sorted by `ds.StoreId ASC, DeficitQuantity DESC`.
- **`R2` (Expired Stock Value):** Filters `WHERE sb.ExpiryDate <= CAST(GETDATE() AS DATE)`, summing `ExpiredUnits` and `ExpiredStockValue = SUM(sb.QuantityAvailable * sb.UnitCost)` ordered by `ExpiredStockValue DESC`.
- **`R3` (Best-Selling Products per Store):** Joins `Orders`, `OrderItems`, `DarkStores`, and `Products` where `o.Status <> N'Cancelled'`, summing `TotalUnitsSold` and `TotalRevenue = SUM(oi.LineTotal)` ordered by `ds.StoreId ASC, TotalUnitsSold DESC, TotalRevenue DESC`.

### 3.4 Transaction & Locking Design
- **`PlaceOrder`:** Opens a `SqlTransaction`, validates customer and active store, locks eligible non-expired batches via `StockBatches WITH (UPDLOCK, ROWLOCK)`, deducts quantities in FEFO order, validates any coupon, inserts `Orders` and `OrderItems`, and commits—rolling back on any validation or stock error.
- **`UpdateOrderStatus`:** Locks the target order row via `Orders WITH (UPDLOCK, ROWLOCK)` (`GetOrderByIdForUpdate`), validates the forward state transition, claims the lowest-ID available rider via `Riders WITH (UPDLOCK, ROWLOCK)` when moving to `OutForDelivery`, or releases the assigned rider when moving to `Delivered`.
- **`CancelOrder`:** Locks the order row via `Orders WITH (UPDLOCK, ROWLOCK)`, confirms `Status` is `Placed` or `Packed`, reads all `(BatchId, Quantity)` rows from `OrderItems`, increments `StockBatches.QuantityAvailable` per batch, sets `Orders.Status = 'Cancelled'`, and commits.

---

## 4. Application Architecture & Complete Code Reference

### 4.1 Layered Architecture

```text
+-------------------------------------------------------------------+
| QuickCommerceApp.Main (MainModule)                                |
|   Interactive Console Menu (0-10), Input Validation, Formatting   |
+---------------------------------+---------------------------------+
                                  | calls IDarkStoreService
                                  v
+-------------------------------------------------------------------+
| QuickCommerceApp.Dao (IDarkStoreService, DarkStoreServiceImpl)    |
|   Parameterized ADO.NET, FEFO, Coupons, Lifecycle, FR5, R1-R3     |
+--------------------+-------------------------+--------------------+
                     | uses                    | throws
                     v                         v
+-------------------------------+  +--------------------------------+
| QuickCommerceApp.Util         |  | QuickCommerceApp.Exceptions    |
| DbPropertyReader              |  | QuickCommerceException & 5     |
| DbConnectionUtil              |  | specialized domain exceptions  |
+--------------------+----------+  +--------------------------------+
                     | maps to/from
                     v
+-------------------------------------------------------------------+
| QuickCommerceApp.Entity                                           |
|   DarkStore, Product, StockBatch, Customer, Coupon, Rider,        |
|   Order, OrderItem                                                |
+-------------------------------------------------------------------+
```

### 4.2 Entity Classes (`QuickCommerceApp.Entity`)

Every entity class uses private backing fields, public properties, a parameterless constructor (initializing non-nullable strings/defaults), and a full parameterized constructor.

| Class | File | Properties & C# Data Types | Constructors |
| --- | --- | --- | --- |
| `DarkStore` | `Entity/DarkStore.cs` | `StoreId` (`int`), `StoreName` (`string`), `City` (`string`), `Address` (`string`), `IsActive` (`bool`) | `DarkStore()`, `DarkStore(int storeId, string storeName, string city, string address, bool isActive)` |
| `Product` | `Entity/Product.cs` | `ProductId` (`int`), `ProductName` (`string`), `Category` (`string`), `UnitPrice` (`decimal`), `ReorderLevel` (`int`) | `Product()`, `Product(int productId, string productName, string category, decimal unitPrice, int reorderLevel)` |
| `StockBatch` | `Entity/StockBatch.cs` | `BatchId` (`int`), `StoreId` (`int`), `ProductId` (`int`), `QuantityAvailable` (`int`), `UnitCost` (`decimal`), `ExpiryDate` (`DateTime`), `ReceivedDate` (`DateTime`) | `StockBatch()`, `StockBatch(int batchId, int storeId, int productId, int quantityAvailable, decimal unitCost, DateTime expiryDate, DateTime receivedDate)` |
| `Customer` | `Entity/Customer.cs` | `CustomerId` (`int`), `FullName` (`string`), `Phone` (`string`), `Email` (`string`), `DeliveryAddress` (`string`) | `Customer()`, `Customer(int customerId, string fullName, string phone, string email, string deliveryAddress)` |
| `Coupon` | `Entity/Coupon.cs` | `CouponId` (`int`), `CouponCode` (`string`), `DiscountAmount` (`decimal`), `MinCartValue` (`decimal`), `ValidFrom` (`DateTime`), `ValidTo` (`DateTime`), `IsActive` (`bool`) | `Coupon()`, `Coupon(int couponId, string couponCode, decimal discountAmount, decimal minCartValue, DateTime validFrom, DateTime validTo, bool isActive)` |
| `Rider` | `Entity/Rider.cs` | `RiderId` (`int`), `FullName` (`string`), `Phone` (`string`), `VehicleNumber` (`string`), `IsAvailable` (`bool`) | `Rider()`, `Rider(int riderId, string fullName, string phone, string vehicleNumber, bool isAvailable)` |
| `Order` | `Entity/Order.cs` | `OrderId` (`int`), `CustomerId` (`int`), `StoreId` (`int`), `RiderId` (`int?`), `CouponId` (`int?`), `OrderDate` (`DateTime`), `Status` (`string`, default `"Placed"`), `SubTotal` (`decimal`), `DiscountAmount` (`decimal`), `DeliveryFee` (`decimal`), `GrandTotal` (`decimal`) | `Order()`, `Order(int orderId, int customerId, int storeId, int? riderId, int? couponId, DateTime orderDate, string status, decimal subTotal, decimal discountAmount, decimal deliveryFee, decimal grandTotal)` |
| `OrderItem` | `Entity/OrderItem.cs` | `OrderItemId` (`int`), `OrderId` (`int`), `ProductId` (`int`), `BatchId` (`int`), `Quantity` (`int`), `UnitPrice` (`decimal`), `LineTotal` (`decimal`) | `OrderItem()`, `OrderItem(int orderItemId, int orderId, int productId, int batchId, int quantity, decimal unitPrice, decimal lineTotal)` |

### 4.3 Exceptions Layer (`QuickCommerceApp.Exceptions`)

All custom exceptions inherit from `QuickCommerceException` (which inherits from `System.Exception`) and implement the standard three constructors: `()`, `(string message)`, and `(string message, Exception innerException)`.

| Exception Class | Base Class | When Thrown |
| --- | --- | --- |
| `QuickCommerceException` | `Exception` | Base domain exception; also thrown directly for null/empty/invalid inputs (null entities, blank store/product fields, negative prices/costs/reorder levels, non-positive batch or cart quantities, empty cart, inactive `DarkStore`, or missing `ConnectionStrings:QuickCommerce` config). |
| `EntityNotFoundException` | `QuickCommerceException` | Thrown when a referenced `StoreId`, `ProductId`, `CustomerId`, or `OrderId` does not exist in SQL Server (`AddStockBatch`, `PlaceOrder`, `UpdateOrderStatus`, `CancelOrder`). |
| `ExpiredBatchException` | `QuickCommerceException` | Thrown by `AddStockBatch` when `ExpiryDate.Date <= DateTime.Today`, and by `PlaceOrder` when `totalValidStock == 0 && expiredStock > 0` for a requested product at a store. |
| `InsufficientStockException` | `QuickCommerceException` | Thrown by `PlaceOrder` when `totalValidStock < item.Quantity` (and not purely an expired-only stock condition), triggering full transaction rollback. |
| `InvalidCouponException` | `QuickCommerceException` | Thrown by `ValidateAndResolveCoupon` when the coupon code does not exist, `IsActive == false`, `Today` is outside `[ValidFrom, ValidTo]`, or `SubTotal < MinCartValue`. |
| `InvalidOrderStateException` | `QuickCommerceException` | Thrown by `UpdateOrderStatus` (empty status, disallowed transition, or no riders with `IsAvailable = 1`), `CancelOrder` (status other than `Placed` or `Packed`), and `MainModule.HandleUpdateOrderStatus` (invalid menu choice). |

### 4.4 Utility Layer (`QuickCommerceApp.Util`)

| Class | Method Signature | Behavior |
| --- | --- | --- |
| `DbPropertyReader` | `private static IConfigurationRoot BuildConfiguration()` | Resolves `appsettings.json` from `AppContext.BaseDirectory` (falling back to `Directory.GetCurrentDirectory()` if absent) and builds an `IConfigurationRoot`. |
| `DbPropertyReader` | `public static string GetConnectionString()` | Reads `ConnectionStrings:QuickCommerce`; throws `QuickCommerceException` if null or whitespace. |
| `DbPropertyReader` | `public static int GetCommandTimeoutSeconds()` | Parses `QuickCommerce:CommandTimeoutSeconds`; returns the configured positive integer or defaults to `30`. |
| `DbConnectionUtil` | `public static SqlConnection GetConnection()` | Fetches the connection string from `DbPropertyReader.GetConnectionString()`, constructs a `SqlConnection`, opens it, and returns the open connection. |

### 4.5 DAO / Service Layer (`QuickCommerceApp.Dao`)

#### DTO & Report Records (`Dao/IDarkStoreService.cs`)

| Record | Fields |
| --- | --- |
| `CartItemRequest` | `(int ProductId, int Quantity)` |
| `StockBatchView` | `(int BatchId, int StoreId, string StoreName, int ProductId, string ProductName, int QuantityAvailable, decimal UnitCost, DateTime ExpiryDate, DateTime ReceivedDate, bool IsExpired)` |
| `RestockSuggestion` | `(int StoreId, string StoreName, int ProductId, string ProductName, int ReorderLevel, int ValidStockQuantity, int UnitsSoldLast30Days, decimal AvgDailySales, int SuggestedReorderQuantity)` |
| `LowStockReportItem` | `(int StoreId, string StoreName, string City, int ProductId, string ProductName, string Category, int ReorderLevel, int ValidStockQuantity, int DeficitQuantity)` |
| `ExpiredStockReportItem` | `(int StoreId, string StoreName, string City, int ProductId, string ProductName, int ExpiredUnits, decimal ExpiredStockValue)` |
| `BestSellingProductReportItem` | `(int StoreId, string StoreName, string City, int ProductId, string ProductName, string Category, int TotalUnitsSold, decimal TotalRevenue)` |

#### `IDarkStoreService` & `DarkStoreServiceImpl` Method Reference

`DarkStoreServiceImpl` defines constants `StandardDeliveryFee = 25.00m`, `FreeDeliveryThreshold = 500.00m`, and `RestockTargetDays = 7`.

| Method | Parameters | Return Type | Business Rules Enforced | Exceptions Thrown |
| --- | --- | --- | --- | --- |
| `GetAllDarkStores` | — | `List<DarkStore>` | Lists all stores ordered by `StoreId`. | `QuickCommerceException` (config), `SqlException` |
| `GetAllProducts` | — | `List<Product>` | Lists all products ordered by `ProductId`. | `QuickCommerceException` (config), `SqlException` |
| `GetAllStockBatches` | — | `List<StockBatch>` | Lists all batches ordered by `StoreId, ProductId, ExpiryDate`. | `QuickCommerceException` (config), `SqlException` |
| `GetStockBatchViews` | — | `List<StockBatchView>` | Joins `StockBatches`, `DarkStores`, `Products` and computes `IsExpired` (`ExpiryDate <= CAST(GETDATE() AS DATE)`). | `QuickCommerceException` (config), `SqlException` |
| `GetAllCustomers` | — | `List<Customer>` | Lists all customers ordered by `CustomerId`. | `QuickCommerceException` (config), `SqlException` |
| `GetAllCoupons` | — | `List<Coupon>` | Lists all coupons ordered by `CouponId`. | `QuickCommerceException` (config), `SqlException` |
| `GetAllRiders` | — | `List<Rider>` | Lists all riders ordered by `RiderId`. | `QuickCommerceException` (config), `SqlException` |
| `GetAllOrders` | — | `List<Order>` | Lists all orders ordered by `OrderId DESC`. | `QuickCommerceException` (config), `SqlException` |
| `GetOrderItemsByOrderId` | `int orderId` | `List<OrderItem>` | Lists batch-allocated line items for `orderId` ordered by `OrderItemId`. | `QuickCommerceException` (config), `SqlException` |
| `AddDarkStore` | `DarkStore store` | `int` | Validates non-null `store` and non-blank `StoreName`, `City`, `Address`; inserts trimmed values and assigns `store.StoreId`. | `QuickCommerceException`, `SqlException` (duplicate `(StoreName, City)`) |
| `AddProduct` | `Product product` | `int` | Validates non-null `product`, non-blank `ProductName`/`Category`, `UnitPrice >= 0`, `ReorderLevel >= 0`; assigns `product.ProductId`. | `QuickCommerceException`, `SqlException` (duplicate `ProductName`) |
| `AddStockBatch` | `StockBatch batch` | `int` | Validates non-null `batch`, `QuantityAvailable > 0`, `UnitCost >= 0`, `ExpiryDate.Date > DateTime.Today`, and existing `StoreId`/`ProductId`; assigns `batch.BatchId`. | `QuickCommerceException`, `ExpiredBatchException`, `EntityNotFoundException` |
| `PlaceOrder` | `int customerId, int storeId, List<CartItemRequest> items, string? couponCode` | `Order` | Non-empty cart; consolidates duplicate `ProductId`s; `Quantity > 0`; verifies customer & active store; locks & deducts valid batches in FEFO order (`BR1`–`BR3`); validates coupon (`BR4`); calculates `decimal` totals (`>= 500.00m` free delivery); atomic commit/rollback. | `QuickCommerceException`, `EntityNotFoundException`, `ExpiredBatchException`, `InsufficientStockException`, `InvalidCouponException` |
| `UpdateOrderStatus` | `int orderId, string newStatus` | `Order` | Locks order row; enforces `Placed -> Packed -> OutForDelivery -> Delivered`; claims lowest-ID available rider on `OutForDelivery`; releases rider on `Delivered`; atomic commit/rollback. | `EntityNotFoundException`, `InvalidOrderStateException` |
| `CancelOrder` | `int orderId` | `Order` | Locks order row; requires `Status` in `{"Placed", "Packed"}`; restores `OrderItems.Quantity` to original `StockBatches.BatchId`; sets `Status = 'Cancelled'`; atomic commit/rollback. | `EntityNotFoundException`, `InvalidOrderStateException` |
| `GetRestockSuggestions` | — | `List<RestockSuggestion>` | Queries `vw_StoreInventorySummary` (`ValidStockQuantity < ReorderLevel`) + 30-day non-cancelled sales (`FR5`); computes `AvgDailySales` and `SuggestedReorderQuantity`. | `QuickCommerceException` (config), `SqlException` |
| `GetLowStockReport` | — | `List<LowStockReportItem>` | Runs `R1` query (`ValidStockQuantity < ReorderLevel`), ordered by `StoreId ASC, DeficitQuantity DESC`. | `QuickCommerceException` (config), `SqlException` |
| `GetExpiredStockReport` | — | `List<ExpiredStockReportItem>` | Runs `R2` query (`ExpiryDate <= CAST(GETDATE() AS DATE)`), ordered by `ExpiredStockValue DESC`. | `QuickCommerceException` (config), `SqlException` |
| `GetBestSellingProductsReport` | — | `List<BestSellingProductReportItem>` | Runs `R3` query (`o.Status <> 'Cancelled'`), ordered by `StoreId ASC, TotalUnitsSold DESC, TotalRevenue DESC`. | `QuickCommerceException` (config), `SqlException` |

### 4.6 Main Module (`QuickCommerceApp.Main.MainModule`)

`MainModule` is annotated with `[ExcludeFromCodeCoverage]` and serves as the interactive console UI (`StartupObject`):
- **Menu Options (`0`–`10`):**
  - `1`: View Dark Stores, Products & Stock Batches (`FR1`)
  - `2`: Add New Dark Store (`FR1`)
  - `3`: Add New Product (`FR1`)
  - `4`: Add Incoming Stock Batch (`FR1`)
  - `5`: Place Order with FEFO & Coupon Validation (`FR2`) — displays allocated `OrderItems` by `BatchId`
  - `6`: Update Order Status & Rider Assignment (`FR3`) — sub-choices `1` (`Packed`), `2` (`OutForDelivery`), `3` (`Delivered`)
  - `7`: Cancel Order & Restore Batch Stock (`FR4`)
  - `8`: View Restock Suggestions (`FR5`)
  - `9`: Reports Sub-Menu (`1` = R1 Low Stock, `2` = R2 Expired Stock, `3` = R3 Best Sellers, `4` = Run All Reports)
  - `10`: View Customers, Coupons, Riders & Orders
  - `0`: Exit application
- **Input Validation Helpers:** `ReadRequiredString`, `ReadPositiveInt`, `ReadNonNegativeInt`, `ReadNonNegativeDecimal`, `ReadDate` (`yyyy-MM-dd`), `ReadYesNo` (`y`/`yes`/`n`/`no`), and `Truncate` for fixed-width console tables.
- **Exception Flow:** Catches `QuickCommerceException` (`[Business Rule Error] ...`) and general `Exception` (`[System Error] ...`) inside the main loop so invalid operations never crash the CLI session.

---

## 5. Business Rules (`BR1`–`BR4`) & Core Logic

1. **`BR1` — FEFO Batch Allocation:**
   - Before allocation, `PlaceOrder` groups duplicate `ProductId` entries in the cart (`items.GroupBy(i => i.ProductId)`).
   - `GetValidFefoBatches` queries `StockBatches WITH (UPDLOCK, ROWLOCK)` ordered by `ORDER BY ExpiryDate ASC, BatchId ASC`.
   - Deduction loops through batches using `Math.Min(remaining, available)` and inserts one `OrderItems` row per consumed `BatchId`, ensuring full batch traceability.
2. **`BR2` — Expiry Rejection & Skipping:**
   - `AddStockBatch` rejects any incoming batch with `batch.ExpiryDate.Date <= DateTime.Today` by throwing `ExpiredBatchException`.
   - `GetValidFefoBatches` filters `ExpiryDate > CAST(GETDATE() AS DATE)` so expired batches are never selected during order fulfilment.
   - If `totalValidStock < item.Quantity`, `PlaceOrder` checks `GetExpiredStockQuantity`; when `totalValidStock == 0 && expiredStock > 0`, it throws `ExpiredBatchException` rather than generic `InsufficientStockException`.
3. **`BR3` — Stock Sufficiency & Atomic Rollback:**
   - If `totalValidStock < item.Quantity` (with non-zero valid stock or zero total stock), `PlaceOrder` throws `InsufficientStockException`.
   - Because all batch deductions occur inside `SqlTransaction`, any failure on item *k* rolls back deductions made for items `1..k-1`, leaving `StockBatches` and `Orders` completely unchanged.
4. **`BR4` — Coupon Validation & Discount Cap:**
   - When `couponCode` is non-whitespace, `ValidateAndResolveCoupon` verifies the coupon exists, `IsActive = 1`, `CAST(GETDATE() AS DATE) BETWEEN ValidFrom AND ValidTo`, and `SubTotal >= MinCartValue`.
   - Applied discount is capped at the cart subtotal via `Math.Min(discountAmount, subTotal)` so `GrandTotal` never becomes distorted by oversized coupon amounts.
5. **Order Lifecycle State Machine (`FR3` & `FR4`):**
   ```text
   [Placed] --(UpdateOrderStatus: "Packed")--> [Packed] --(UpdateOrderStatus: "OutForDelivery")--> [OutForDelivery] --(UpdateOrderStatus: "Delivered")--> [Delivered]
      |                                            |      (Claims lowest-ID rider: IsAvailable=0)                       (Releases rider: IsAvailable=1)
      +--(CancelOrder)--> [Cancelled] <------------+
          (Restores OrderItems.Quantity back to original StockBatches.BatchId)
   ```
6. **Exact `decimal` Order Total Formula:**
   - `LineTotal = UnitPrice * Quantity` (per batch-split `OrderItem`)
   - `SubTotal = SUM(LineTotal)`
   - `DeliveryFee = (SubTotal >= 500.00m) ? 0.00m : 25.00m`
   - `GrandTotal = SubTotal - DiscountAmount + DeliveryFee`
7. **Restock Suggestion Formula (`FR5`):**
   - Eligible rows: `vw_StoreInventorySummary` where `ValidStockQuantity < ReorderLevel`
   - `AvgDailySales = Math.Round(UnitsSoldLast30Days / 30.0m, 2)` (from non-cancelled orders in last 30 days)
   - `Deficit = ReorderLevel - ValidStockQuantity`
   - `SuggestedReorderQuantity = Math.Max(Deficit, Deficit + (int)Math.Ceiling(AvgDailySales * 7))`

---

## 6. Testing & Code Coverage Report

### 6.1 NUnit 4 Integration Test Suite (25 Test Methods)

All 4 test fixtures inherit from [`QuickCommerceApp.Tests/Helpers/TestDataHelper.cs`](../QuickCommerceApp.Tests/Helpers/TestDataHelper.cs), which initializes `DarkStoreServiceImpl`, captures `SeedCustomerId` and `_originalRiderAvailability` in `[SetUp]`, creates unique GUID-suffixed test stores/products/batches/coupons, tracks created orders, and deletes all test rows in reverse foreign-key order (`OrderItems -> Orders -> Coupons -> StockBatches -> Products -> DarkStores`) plus restores rider availability in `[TearDown]`.

| File | # | Test Method Name | Mapped TC / FR | Type | What It Verifies |
| --- | --- | --- | --- | --- | --- |
| `BusinessRulesTests.cs` | 1 | `TC01_BR1_FefoDeductsEarliestExpiryFirst` | `TC01` / `BR1` | Positive | Orders 7 units across batches of 5 (3 days) & 10 (12 days); drains earlier batch to 0 and later to 8. |
| `BusinessRulesTests.cs` | 2 | `TC01_BR1_AddBatchAndVerifyOrderAllocation` | `TC01` / `BR1` | Positive | Inserts later-expiring batch first to prove FEFO sorts by `ExpiryDate ASC`, not `BatchId`. |
| `BusinessRulesTests.cs` | 3 | `TC02_BR2_ValidNonExpiredBatchSucceeds` | `TC02` / `BR2` | Positive | Confirms future-dated batch succeeds and deducts quantity accurately. |
| `BusinessRulesTests.cs` | 4 | `TC02_BR2_ExpiredBatchRejectedOrSkipped` | `TC02` / `BR2` | Negative | Rejects expired batch in `AddStockBatch` and throws `ExpiredBatchException` on `PlaceOrder` leaving DB untouched. |
| `BusinessRulesTests.cs` | 5 | `TC03_BR3_OrderWithinAvailableStockSucceeds` | `TC03` / `BR3` | Positive | Orders exact batch quantity (8 of 8), confirms `Placed` status and 0 remaining stock. |
| `BusinessRulesTests.cs` | 6 | `TC03_BR3_OrderExceedingStockThrowsInsufficientStockException` | `TC03` / `BR3` | Negative | Multi-item cart fails on item 2; verifies atomic rollback restores item 1 batch and creates no order. |
| `BusinessRulesTests.cs` | 7 | `TC04_BR4_ValidCouponAppliesDiscount` | `TC04` / `BR4` | Positive | Applies `QUICK50` on `350.00m` subtotal (`Discount=50.00m`, `Delivery=25.00m`, `GrandTotal=325.00m`). |
| `BusinessRulesTests.cs` | 8 | `TC04_BR4_ExpiredOrBelowMinCartCouponThrowsInvalidCouponException` | `TC04` / `BR4` | Negative | Rejects `EXPIRED25`, `INACTIVE40`, and below-min-cart `QUICK50` with `InvalidCouponException`. |
| `BusinessRulesTests.cs` | 9 | `TC01_BR2_ExpiryDateBoundaryTodayRejectedAndTomorrowAccepted` | `TC01`/`TC02` / `BR2` | Boundary | Verifies `ExpiryDate == Today` fails in both `AddStockBatch` & `PlaceOrder`, while `Today + 1` succeeds. |
| `BusinessRulesTests.cs` | 10 | `TC03_BR3_StockBoundaryExactZeroNegativeAndOverOne` | `TC03` / `BR3` | Boundary | Verifies `0` & `-1` throw `QuickCommerceException`, `available + 1` throws `InsufficientStockException`, `== available` succeeds. |
| `BusinessRulesTests.cs` | 11 | `TC04_BR4_CouponBoundaryMinCartAndValidityDates` | `TC04` / `BR4` | Boundary | Tests `MinCartValue - 0.01`, future `ValidFrom`, past `ValidTo`, unknown code, `SubTotal == MinCartValue` on `Today..Today`, and discount capping at `SubTotal`. |
| `OrderLifecycleAndReportsTests.cs` | 12 | `TC05_CoreLogic_OrderLifecycleTransitionsSucceed` | `TC05` / `FR3` | Positive/Negative | Verifies `Placed -> Packed -> OutForDelivery -> Delivered`, rider claim/release, and invalid jumps (`Placed -> Delivered`, post-`Delivered`). |
| `OrderLifecycleAndReportsTests.cs` | 13 | `TC05_CoreLogic_DecimalTotalCalculationAccuracy` | `TC05` / `FR2` | Positive | Verifies fractional `decimal` prices (`125.50m`, `199.75m`) with `WELCOME30` (`< 500`) and `FRESH100` (`>= 500`). |
| `OrderLifecycleAndReportsTests.cs` | 14 | `TC06_Reports_R1LowStockReturnsExpectedResults` | `TC06` / `R1` | Positive | Verifies `ValidStockQuantity < ReorderLevel` and `DeficitQuantity == ReorderLevel - ValidStockQuantity`. |
| `OrderLifecycleAndReportsTests.cs` | 15 | `TC06_Reports_R2ExpiredStockValueReturnsExpectedResults` | `TC06` / `R2` | Positive | Verifies positive expired units and valuation from seeded expired stock batches. |
| `OrderLifecycleAndReportsTests.cs` | 16 | `TC06_Reports_R3BestSellingProductsReturnsExpectedResults` | `TC06` / `R3` | Positive | Verifies positive `TotalUnitsSold` and `TotalRevenue` from non-cancelled orders. |
| `OrderLifecycleAndReportsTests.cs` | 17 | `TC05_Boundary_DeliveryFeeThresholdExactAndOneCentBelow` | `TC05` / `FR2` | Boundary | Verifies `499.99m` charges `25.00m` delivery (`524.99m`) while `500.00m` gets `0.00m` free delivery (`500.00m`). |
| `OrderLifecycleAndReportsTests.cs` | 18 | `TC05_Negative_InvalidTransitionsAndNonCancellableStates` | `TC05` / `FR3`–`FR4` | Negative | Tests cancelling `Packed` order, rejecting cancel on `Cancelled`/`OutForDelivery`/`Delivered`, blank/backward status, and zero available riders. |
| `ExceptionAndDemoScenariosTests.cs` | 19 | `TC07_Exceptions_NonExistentIdThrowsEntityNotFoundException` | `TC07` | Negative | Tests `999999` ID for `CustomerId`, `StoreId`, `ProductId`, `UpdateOrderStatus`, and `CancelOrder`. |
| `ExceptionAndDemoScenariosTests.cs` | 20 | `TC08_Validation_InvalidOrEmptyInputRejected` | `TC08` | Negative | Tests blank store/product names, negative unit price, `0`/`-5` batch qty, empty cart, and `0`/`-3` cart qty. |
| `ExceptionAndDemoScenariosTests.cs` | 21 | `DemoA1_EndToEnd_FefoAndExpiredBatchSkip` | `Demo A1` | End-to-End | Skips expired batch (12), drains valid batch 1 (8), partially drains valid batch 2 (3 of 15) with `WELCOME30`. |
| `ExceptionAndDemoScenariosTests.cs` | 22 | `DemoA2_EndToEnd_OverStockRejectionAndCancelRestore` | `Demo A2` | End-to-End | Rolls back over-stock order (17 > 16), places 8-unit order across 2 batches, cancels and verifies exact batch restoration. |
| `ExceptionAndDemoScenariosTests.cs` | 23 | `FR5_RestockSuggestions_ComputesProjectedReorderQuantity` | `FR5` | Positive | Sells 15 units + cancels 3 units; verifies `AvgDailySales = 0.50m`, `SuggestedReorderQuantity = 24`, and excludes healthy stock. |
| `CrudAndEntityCoverageTests.cs` | 24 | `FR1_Crud_ReadAndInsertCatalogEntitiesPositiveAndNegative` | `FR1` | Positive/Negative | Exercises all 8 `GetAll*` / `GetStockBatchViews` reads, duplicate/null/negative `Add*` errors, inactive store rejection, and cart consolidation. |
| `CrudAndEntityCoverageTests.cs` | 25 | `EntitiesAndExceptions_ConstructorsPropertiesAndConfigCovered` | Coverage | Unit/Integration | Exercises parameterless & property setters on all 8 entities, all exception constructors, `DbPropertyReader`, and all 5 report/view DTO records. |

### 6.2 Code Coverage Report (`CoverageReport/Summary.txt`)

Report generated on `17-12-2026 - 10:17:19` via Cobertura parser and ReportGenerator `5.6.3.0` (`MainModule` excluded via `[ExcludeFromCodeCoverage]`):

| Metric | Result | Details |
| --- | --- | --- |
| **Line coverage** | **98.9%** | `1017` covered / `1028` coverable lines (`11` uncovered) |
| **Branch coverage** | **96%** | `144` covered / `150` total branches |
| **Method coverage** | **99.5%** | `231` covered / `232` total methods (`97.8%` full method coverage: `227` / `232`) |
| **Scope** | `1` assembly | `23` classes across `18` source files |

#### Per-Class Coverage Breakdown

| Class | Line Coverage | Covered / Coverable Lines | Branch Coverage |
| --- | --- | --- | --- |
| `QuickCommerceApp.Dao.BestSellingProductReportItem` | `100%` | `9 / 9` | `—` |
| `QuickCommerceApp.Dao.CartItemRequest` | `100%` | `1 / 1` | `—` |
| `QuickCommerceApp.Dao.DarkStoreServiceImpl` | `99.3%` | `636 / 640` | `98.5%` (`140 / 142`) |
| `QuickCommerceApp.Dao.ExpiredStockReportItem` | `100%` | `8 / 8` | `—` |
| `QuickCommerceApp.Dao.LowStockReportItem` | `100%` | `10 / 10` | `—` |
| `QuickCommerceApp.Dao.RestockSuggestion` | `100%` | `10 / 10` | `—` |
| `QuickCommerceApp.Dao.StockBatchView` | `100%` | `11 / 11` | `—` |
| `QuickCommerceApp.Entity.Coupon` | `100%` | `35 / 35` | `—` |
| `QuickCommerceApp.Entity.Customer` | `100%` | `25 / 25` | `—` |
| `QuickCommerceApp.Entity.DarkStore` | `100%` | `24 / 24` | `—` |
| `QuickCommerceApp.Entity.Order` | `100%` | `51 / 51` | `—` |
| `QuickCommerceApp.Entity.OrderItem` | `100%` | `34 / 34` | `—` |
| `QuickCommerceApp.Entity.Product` | `100%` | `23 / 23` | `—` |
| `QuickCommerceApp.Entity.Rider` | `100%` | `24 / 24` | `—` |
| `QuickCommerceApp.Entity.StockBatch` | `100%` | `34 / 34` | `—` |
| `QuickCommerceApp.Exceptions.EntityNotFoundException` | `100%` | `9 / 9` | `—` |
| `QuickCommerceApp.Exceptions.ExpiredBatchException` | `100%` | `9 / 9` | `—` |
| `QuickCommerceApp.Exceptions.InsufficientStockException` | `100%` | `9 / 9` | `—` |
| `QuickCommerceApp.Exceptions.InvalidCouponException` | `100%` | `9 / 9` | `—` |
| `QuickCommerceApp.Exceptions.InvalidOrderStateException` | `100%` | `9 / 9` | `—` |
| `QuickCommerceApp.Exceptions.QuickCommerceException` | `100%` | `9 / 9` | `—` |
| `QuickCommerceApp.Util.DbConnectionUtil` | `100%` | `6 / 6` | `—` |
| `QuickCommerceApp.Util.DbPropertyReader` | `75.8%` | `22 / 29` | `50%` (`4 / 8`) |

*(Note: The 7 uncovered lines in `DbPropertyReader` correspond to defensive fallback branches when `appsettings.json` is absent or misconfigured, and the 4 uncovered lines in `DarkStoreServiceImpl` correspond to defensive error paths such as missing `OrderId` during internal readback.)*

---

## 7. Demo Scenarios Walkthrough (`A1` & `A2`)

### 7.1 Demo Scenario `A1`: End-to-End FEFO Allocation, Expired Batch Skip & Coupon Validation
- **Setup (Console / Automated `DemoA1_EndToEnd_FefoAndExpiredBatchSkip`):**
  - Store has a product (`UnitPrice = 68.00`) across 3 batches:
    1. Expired batch (`ExpiryDate = Today - 2 days`, `Qty = 12`)
    2. Earliest valid batch (`ExpiryDate = Today + 2 days`, `Qty = 8`)
    3. Later valid batch (`ExpiryDate = Today + 7 days`, `Qty = 15`)
- **Action:** Place an order for **11 units** with coupon `WELCOME30` (`Discount = 30.00`, `MinCartValue = 150.00`) via Console **Option 5**.
- **Expected & Verified Result:**
  - `SubTotal = 11 * 68.00 = 748.00` (`>= 500.00`, so `DeliveryFee = 0.00`)
  - `DiscountAmount = 30.00`, `GrandTotal = 718.00`, `Status = "Placed"`
  - Expired batch remains untouched at `12` units.
  - Earliest valid batch drops from `8` to `0` units (`OrderItem` 1: `Qty = 8`).
  - Later valid batch drops from `15` to `12` units (`OrderItem` 2: `Qty = 3`).

### 7.2 Demo Scenario `A2`: Over-Stock Rejection & Order Cancellation Stock Restoration
- **Setup (Console / Automated `DemoA2_EndToEnd_OverStockRejectionAndCancelRestore`):**
  - Store has a product (`UnitPrice = 95.00`) across 2 valid batches: `Batch 1 (Qty = 6, +4 days)` and `Batch 2 (Qty = 10, +10 days)` — total `16` units.
- **Step 1 (Over-Stock Rejection):** Attempt **Option 5** with **17 units**.
  - **Expected & Verified Result:** Throws `InsufficientStockException`; `SqlTransaction.Rollback()` leaves `Batch 1 = 6`, `Batch 2 = 10`, and `Orders` count unchanged.
- **Step 2 (Valid Multi-Batch Order + Cancellation):** Place a valid order for **8 units** (`Batch 1 -> 0`, `Batch 2 -> 8`), then run **Option 7** (`CancelOrder`) on the returned `OrderId`.
  - **Expected & Verified Result:** `Order.Status` updates to `"Cancelled"`, and `StockBatches` are restored to exact pre-order values (`Batch 1 = 6`, `Batch 2 = 10`).

---

## 8. Assumptions & AI Assistance Disclosure

### 8.1 Assumptions
1. **SQL Server Track:** Implemented against Microsoft SQL Server (`Quickecommerce`) using `Microsoft.Data.SqlClient` and `appsettings.json`.
2. **Expiry Boundary:** `ExpiryDate <= Today` is treated as expired everywhere (`01_schema.sql`, `03_reports.sql`, `DarkStoreServiceImpl`).
3. **Delivery Fee & Coupon Application:** Orders with `SubTotal >= 500.00m` receive free delivery (`0.00m`); otherwise `25.00m` applies. Valid coupons discount `Math.Min(DiscountAmount, SubTotal)`.
4. **Restock Buffer (`FR5`):** `SuggestedReorderQuantity = Math.Max(Deficit, Deficit + Ceiling(AvgDailySales * 7))` for items below `ReorderLevel`.
5. **Coverage Scope:** `MainModule` is excluded from coverage via `[ExcludeFromCodeCoverage]` because it is an interactive console loop wrapping `IDarkStoreService`.

### 8.2 AI Assistance Disclosure
Portions of the NUnit test fixtures (`TestDataHelper.cs`, `BusinessRulesTests.cs`, `OrderLifecycleAndReportsTests.cs`, `ExceptionAndDemoScenariosTests.cs`, `CrudAndEntityCoverageTests.cs`), solution structure (`QuickCommerceCapstone.sln`), and technical documentation (`README.md`, `docs/ER_Diagram.md`, `docs/PROJECT_REPORT.md`, `docs/SPRINT_PLAN.md`) were drafted with AI coding assistance and cross-verified against the source code, SQL scripts, and Cobertura coverage artifacts.
