using Microsoft.Data.SqlClient;
using QuickCommerceApp.Entity;
using QuickCommerceApp.Exceptions;
using QuickCommerceApp.Util;

namespace QuickCommerceApp.Dao
{
    public class DarkStoreServiceImpl : IDarkStoreService
    {
        private const decimal StandardDeliveryFee = 25.00m;
        private const decimal FreeDeliveryThreshold = 500.00m;
        private const int RestockTargetDays = 7;

        public List<DarkStore> GetAllDarkStores()
        {
            const string sql = @"
                SELECT StoreId, StoreName, City, Address, IsActive
                FROM DarkStores
                ORDER BY StoreId;";

            List<DarkStore> stores = new();
            using SqlConnection conn = DbConnectionUtil.GetConnection();
            using SqlCommand cmd = CreateCommand(sql, conn);
            using SqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                stores.Add(new DarkStore(
                    GetInt(reader, "StoreId"),
                    GetString(reader, "StoreName"),
                    GetString(reader, "City"),
                    GetString(reader, "Address"),
                    GetBool(reader, "IsActive")));
            }

            return stores;
        }

        public List<Product> GetAllProducts()
        {
            const string sql = @"
                SELECT ProductId, ProductName, Category, UnitPrice, ReorderLevel
                FROM Products
                ORDER BY ProductId;";

            List<Product> products = new();
            using SqlConnection conn = DbConnectionUtil.GetConnection();
            using SqlCommand cmd = CreateCommand(sql, conn);
            using SqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                products.Add(new Product(
                    GetInt(reader, "ProductId"),
                    GetString(reader, "ProductName"),
                    GetString(reader, "Category"),
                    GetDecimal(reader, "UnitPrice"),
                    GetInt(reader, "ReorderLevel")));
            }

            return products;
        }

        public List<StockBatch> GetAllStockBatches()
        {
            const string sql = @"
                SELECT BatchId, StoreId, ProductId, QuantityAvailable, UnitCost, ExpiryDate, ReceivedDate
                FROM StockBatches
                ORDER BY StoreId, ProductId, ExpiryDate;";

            List<StockBatch> batches = new();
            using SqlConnection conn = DbConnectionUtil.GetConnection();
            using SqlCommand cmd = CreateCommand(sql, conn);
            using SqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                batches.Add(new StockBatch(
                    GetInt(reader, "BatchId"),
                    GetInt(reader, "StoreId"),
                    GetInt(reader, "ProductId"),
                    GetInt(reader, "QuantityAvailable"),
                    GetDecimal(reader, "UnitCost"),
                    GetDateTime(reader, "ExpiryDate"),
                    GetDateTime(reader, "ReceivedDate")));
            }

            return batches;
        }

        public List<StockBatchView> GetStockBatchViews()
        {
            const string sql = @"
                SELECT
                    sb.BatchId,
                    sb.StoreId,
                    ds.StoreName,
                    sb.ProductId,
                    p.ProductName,
                    sb.QuantityAvailable,
                    sb.UnitCost,
                    sb.ExpiryDate,
                    sb.ReceivedDate,
                    CAST(CASE WHEN sb.ExpiryDate <= CAST(GETDATE() AS DATE) THEN 1 ELSE 0 END AS BIT) AS IsExpired
                FROM StockBatches sb
                INNER JOIN DarkStores ds ON sb.StoreId = ds.StoreId
                INNER JOIN Products p ON sb.ProductId = p.ProductId
                ORDER BY sb.StoreId, sb.ProductId, sb.ExpiryDate;";

            List<StockBatchView> views = new();
            using SqlConnection conn = DbConnectionUtil.GetConnection();
            using SqlCommand cmd = CreateCommand(sql, conn);
            using SqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                views.Add(new StockBatchView(
                    GetInt(reader, "BatchId"),
                    GetInt(reader, "StoreId"),
                    GetString(reader, "StoreName"),
                    GetInt(reader, "ProductId"),
                    GetString(reader, "ProductName"),
                    GetInt(reader, "QuantityAvailable"),
                    GetDecimal(reader, "UnitCost"),
                    GetDateTime(reader, "ExpiryDate"),
                    GetDateTime(reader, "ReceivedDate"),
                    GetBool(reader, "IsExpired")));
            }

            return views;
        }

        public List<Customer> GetAllCustomers()
        {
            const string sql = @"
                SELECT CustomerId, FullName, Phone, Email, DeliveryAddress
                FROM Customers
                ORDER BY CustomerId;";

            List<Customer> customers = new();
            using SqlConnection conn = DbConnectionUtil.GetConnection();
            using SqlCommand cmd = CreateCommand(sql, conn);
            using SqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                customers.Add(new Customer(
                    GetInt(reader, "CustomerId"),
                    GetString(reader, "FullName"),
                    GetString(reader, "Phone"),
                    GetString(reader, "Email"),
                    GetString(reader, "DeliveryAddress")));
            }

            return customers;
        }

        public List<Coupon> GetAllCoupons()
        {
            const string sql = @"
                SELECT CouponId, CouponCode, DiscountAmount, MinCartValue, ValidFrom, ValidTo, IsActive
                FROM Coupons
                ORDER BY CouponId;";

            List<Coupon> coupons = new();
            using SqlConnection conn = DbConnectionUtil.GetConnection();
            using SqlCommand cmd = CreateCommand(sql, conn);
            using SqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                coupons.Add(new Coupon(
                    GetInt(reader, "CouponId"),
                    GetString(reader, "CouponCode"),
                    GetDecimal(reader, "DiscountAmount"),
                    GetDecimal(reader, "MinCartValue"),
                    GetDateTime(reader, "ValidFrom"),
                    GetDateTime(reader, "ValidTo"),
                    GetBool(reader, "IsActive")));
            }

            return coupons;
        }

        public List<Rider> GetAllRiders()
        {
            const string sql = @"
                SELECT RiderId, FullName, Phone, VehicleNumber, IsAvailable
                FROM Riders
                ORDER BY RiderId;";

            List<Rider> riders = new();
            using SqlConnection conn = DbConnectionUtil.GetConnection();
            using SqlCommand cmd = CreateCommand(sql, conn);
            using SqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                riders.Add(new Rider(
                    GetInt(reader, "RiderId"),
                    GetString(reader, "FullName"),
                    GetString(reader, "Phone"),
                    GetString(reader, "VehicleNumber"),
                    GetBool(reader, "IsAvailable")));
            }

            return riders;
        }

        public List<Order> GetAllOrders()
        {
            const string sql = @"
                SELECT OrderId, CustomerId, StoreId, RiderId, CouponId, OrderDate, Status, SubTotal, DiscountAmount, DeliveryFee, GrandTotal
                FROM Orders
                ORDER BY OrderId DESC;";

            List<Order> orders = new();
            using SqlConnection conn = DbConnectionUtil.GetConnection();
            using SqlCommand cmd = CreateCommand(sql, conn);
            using SqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                orders.Add(MapOrder(reader));
            }

            return orders;
        }

        public List<OrderItem> GetOrderItemsByOrderId(int orderId)
        {
            const string sql = @"
                SELECT OrderItemId, OrderId, ProductId, BatchId, Quantity, UnitPrice, LineTotal
                FROM OrderItems
                WHERE OrderId = @orderId
                ORDER BY OrderItemId;";

            List<OrderItem> items = new();
            using SqlConnection conn = DbConnectionUtil.GetConnection();
            using SqlCommand cmd = CreateCommand(sql, conn);
            cmd.Parameters.AddWithValue("@orderId", orderId);
            using SqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                items.Add(new OrderItem(
                    GetInt(reader, "OrderItemId"),
                    GetInt(reader, "OrderId"),
                    GetInt(reader, "ProductId"),
                    GetInt(reader, "BatchId"),
                    GetInt(reader, "Quantity"),
                    GetDecimal(reader, "UnitPrice"),
                    GetDecimal(reader, "LineTotal")));
            }

            return items;
        }

        public int AddDarkStore(DarkStore store)
        {
            if (store is null)
            {
                throw new QuickCommerceException("Dark store details cannot be null.");
            }

            if (string.IsNullOrWhiteSpace(store.StoreName) ||
                string.IsNullOrWhiteSpace(store.City) ||
                string.IsNullOrWhiteSpace(store.Address))
            {
                throw new QuickCommerceException("Store name, city, and address are required.");
            }

            const string sql = @"
                INSERT INTO DarkStores (StoreName, City, Address, IsActive)
                VALUES (@storeName, @city, @address, @isActive);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using SqlConnection conn = DbConnectionUtil.GetConnection();
            using SqlCommand cmd = CreateCommand(sql, conn);
            cmd.Parameters.AddWithValue("@storeName", store.StoreName.Trim());
            cmd.Parameters.AddWithValue("@city", store.City.Trim());
            cmd.Parameters.AddWithValue("@address", store.Address.Trim());
            cmd.Parameters.AddWithValue("@isActive", store.IsActive);

            int newId = Convert.ToInt32(cmd.ExecuteScalar());
            store.StoreId = newId;
            return newId;
        }

        public int AddProduct(Product product)
        {
            if (product is null)
            {
                throw new QuickCommerceException("Product details cannot be null.");
            }

            if (string.IsNullOrWhiteSpace(product.ProductName) || string.IsNullOrWhiteSpace(product.Category))
            {
                throw new QuickCommerceException("Product name and category are required.");
            }

            if (product.UnitPrice < 0m)
            {
                throw new QuickCommerceException("Unit price cannot be negative.");
            }

            if (product.ReorderLevel < 0)
            {
                throw new QuickCommerceException("Reorder level cannot be negative.");
            }

            const string sql = @"
                INSERT INTO Products (ProductName, Category, UnitPrice, ReorderLevel)
                VALUES (@productName, @category, @unitPrice, @reorderLevel);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using SqlConnection conn = DbConnectionUtil.GetConnection();
            using SqlCommand cmd = CreateCommand(sql, conn);
            cmd.Parameters.AddWithValue("@productName", product.ProductName.Trim());
            cmd.Parameters.AddWithValue("@category", product.Category.Trim());
            cmd.Parameters.AddWithValue("@unitPrice", product.UnitPrice);
            cmd.Parameters.AddWithValue("@reorderLevel", product.ReorderLevel);

            int newId = Convert.ToInt32(cmd.ExecuteScalar());
            product.ProductId = newId;
            return newId;
        }

        public int AddStockBatch(StockBatch batch)
        {
            if (batch is null)
            {
                throw new QuickCommerceException("Stock batch details cannot be null.");
            }

            if (batch.QuantityAvailable <= 0)
            {
                throw new QuickCommerceException("Incoming batch quantity must be greater than zero.");
            }

            if (batch.UnitCost < 0m)
            {
                throw new QuickCommerceException("Unit cost cannot be negative.");
            }

            if (batch.ExpiryDate.Date <= DateTime.Today)
            {
                throw new ExpiredBatchException($"Cannot add already-expired stock batch (ExpiryDate: {batch.ExpiryDate:yyyy-MM-dd}).");
            }

            using SqlConnection conn = DbConnectionUtil.GetConnection();

            EnsureStoreExists(conn, null, batch.StoreId);
            EnsureProductExists(conn, null, batch.ProductId);

            const string sql = @"
                INSERT INTO StockBatches (StoreId, ProductId, QuantityAvailable, UnitCost, ExpiryDate, ReceivedDate)
                VALUES (@storeId, @productId, @quantityAvailable, @unitCost, @expiryDate, @receivedDate);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using SqlCommand cmd = CreateCommand(sql, conn);
            cmd.Parameters.AddWithValue("@storeId", batch.StoreId);
            cmd.Parameters.AddWithValue("@productId", batch.ProductId);
            cmd.Parameters.AddWithValue("@quantityAvailable", batch.QuantityAvailable);
            cmd.Parameters.AddWithValue("@unitCost", batch.UnitCost);
            cmd.Parameters.AddWithValue("@expiryDate", batch.ExpiryDate.Date);
            cmd.Parameters.AddWithValue("@receivedDate", batch.ReceivedDate.Date);

            int newId = Convert.ToInt32(cmd.ExecuteScalar());
            batch.BatchId = newId;
            return newId;
        }

        public Order PlaceOrder(int customerId, int storeId, List<CartItemRequest> items, string? couponCode)
        {
            if (items is null || items.Count == 0)
            {
                throw new QuickCommerceException("Cannot place an order with an empty cart.");
            }

            List<CartItemRequest> consolidatedItems = items
                .GroupBy(i => i.ProductId)
                .Select(g => new CartItemRequest(g.Key, g.Sum(x => x.Quantity)))
                .ToList();

            foreach (CartItemRequest item in consolidatedItems)
            {
                if (item.Quantity <= 0)
                {
                    throw new QuickCommerceException($"Quantity for product {item.ProductId} must be greater than zero.");
                }
            }

            using SqlConnection conn = DbConnectionUtil.GetConnection();
            using SqlTransaction tx = conn.BeginTransaction();

            try
            {
                EnsureCustomerExists(conn, tx, customerId);
                EnsureActiveStoreExists(conn, tx, storeId);

                decimal subTotal = 0.00m;
                List<OrderItem> pendingItems = new();

                foreach (CartItemRequest item in consolidatedItems)
                {
                    (string productName, decimal unitPrice) = GetProductPriceAndName(conn, tx, item.ProductId);

                    List<(int BatchId, int QuantityAvailable)> validBatches = GetValidFefoBatches(conn, tx, storeId, item.ProductId);
                    int totalValidStock = validBatches.Sum(b => b.QuantityAvailable);

                    if (totalValidStock < item.Quantity)
                    {
                        int expiredStock = GetExpiredStockQuantity(conn, tx, storeId, item.ProductId);
                        if (totalValidStock == 0 && expiredStock > 0)
                        {
                            throw new ExpiredBatchException(
                                $"All remaining stock ({expiredStock} units) for '{productName}' at Store {storeId} is expired.");
                        }

                        throw new InsufficientStockException(
                            $"Insufficient valid stock for '{productName}' at Store {storeId}. Requested: {item.Quantity}, Available: {totalValidStock}.");
                    }

                    int remaining = item.Quantity;
                    foreach ((int batchId, int available) in validBatches)
                    {
                        if (remaining <= 0)
                        {
                            break;
                        }

                        int deduct = Math.Min(remaining, available);
                        DeductBatchQuantity(conn, tx, batchId, deduct);

                        decimal lineTotal = unitPrice * deduct;
                        subTotal += lineTotal;
                        pendingItems.Add(new OrderItem(0, 0, item.ProductId, batchId, deduct, unitPrice, lineTotal));
                        remaining -= deduct;
                    }
                }

                int? couponId = null;
                decimal discountAmount = 0.00m;

                if (!string.IsNullOrWhiteSpace(couponCode))
                {
                    (couponId, discountAmount) = ValidateAndResolveCoupon(conn, tx, couponCode.Trim(), subTotal);
                }

                decimal deliveryFee = subTotal >= FreeDeliveryThreshold ? 0.00m : StandardDeliveryFee;
                decimal grandTotal = subTotal - discountAmount + deliveryFee;

                const string insertOrderSql = @"
                    INSERT INTO Orders (CustomerId, StoreId, RiderId, CouponId, OrderDate, Status, SubTotal, DiscountAmount, DeliveryFee, GrandTotal)
                    VALUES (@customerId, @storeId, NULL, @couponId, GETDATE(), N'Placed', @subTotal, @discountAmount, @deliveryFee, @grandTotal);
                    SELECT CAST(SCOPE_IDENTITY() AS INT);";

                int orderId;
                using (SqlCommand orderCmd = CreateCommand(insertOrderSql, conn, tx))
                {
                    orderCmd.Parameters.AddWithValue("@customerId", customerId);
                    orderCmd.Parameters.AddWithValue("@storeId", storeId);
                    orderCmd.Parameters.AddWithValue("@couponId", couponId.HasValue ? (object)couponId.Value : DBNull.Value);
                    orderCmd.Parameters.AddWithValue("@subTotal", subTotal);
                    orderCmd.Parameters.AddWithValue("@discountAmount", discountAmount);
                    orderCmd.Parameters.AddWithValue("@deliveryFee", deliveryFee);
                    orderCmd.Parameters.AddWithValue("@grandTotal", grandTotal);
                    orderId = Convert.ToInt32(orderCmd.ExecuteScalar());
                }

                const string insertItemSql = @"
                    INSERT INTO OrderItems (OrderId, ProductId, BatchId, Quantity, UnitPrice, LineTotal)
                    VALUES (@orderId, @productId, @batchId, @quantity, @unitPrice, @lineTotal);";

                foreach (OrderItem pending in pendingItems)
                {
                    using SqlCommand itemCmd = CreateCommand(insertItemSql, conn, tx);
                    itemCmd.Parameters.AddWithValue("@orderId", orderId);
                    itemCmd.Parameters.AddWithValue("@productId", pending.ProductId);
                    itemCmd.Parameters.AddWithValue("@batchId", pending.BatchId);
                    itemCmd.Parameters.AddWithValue("@quantity", pending.Quantity);
                    itemCmd.Parameters.AddWithValue("@unitPrice", pending.UnitPrice);
                    itemCmd.Parameters.AddWithValue("@lineTotal", pending.LineTotal);
                    itemCmd.ExecuteNonQuery();
                }

                Order createdOrder = GetOrderById(conn, tx, orderId);
                tx.Commit();
                return createdOrder;
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }

        public Order UpdateOrderStatus(int orderId, string newStatus)
        {
            if (string.IsNullOrWhiteSpace(newStatus))
            {
                throw new InvalidOrderStateException("Target order status cannot be empty.");
            }

            string normalizedTarget = newStatus.Trim();

            using SqlConnection conn = DbConnectionUtil.GetConnection();
            using SqlTransaction tx = conn.BeginTransaction();

            try
            {
                Order existing = GetOrderByIdForUpdate(conn, tx, orderId);
                string currentStatus = existing.Status;

                bool isValidTransition =
                    (currentStatus == "Placed" && normalizedTarget == "Packed") ||
                    (currentStatus == "Packed" && normalizedTarget == "OutForDelivery") ||
                    (currentStatus == "OutForDelivery" && normalizedTarget == "Delivered");

                if (!isValidTransition)
                {
                    throw new InvalidOrderStateException(
                        $"Invalid order status transition from '{currentStatus}' to '{normalizedTarget}'. Allowed forward flow: Placed -> Packed -> OutForDelivery -> Delivered.");
                }

                if (normalizedTarget == "OutForDelivery")
                {
                    int riderId = ClaimNextAvailableRider(conn, tx);

                    const string assignSql = @"
                        UPDATE Orders
                        SET Status = N'OutForDelivery', RiderId = @riderId
                        WHERE OrderId = @orderId;";

                    using SqlCommand cmd = CreateCommand(assignSql, conn, tx);
                    cmd.Parameters.AddWithValue("@riderId", riderId);
                    cmd.Parameters.AddWithValue("@orderId", orderId);
                    cmd.ExecuteNonQuery();
                }
                else if (normalizedTarget == "Delivered")
                {
                    const string deliverSql = @"
                        UPDATE Orders
                        SET Status = N'Delivered'
                        WHERE OrderId = @orderId;";

                    using SqlCommand cmd = CreateCommand(deliverSql, conn, tx);
                    cmd.Parameters.AddWithValue("@orderId", orderId);
                    cmd.ExecuteNonQuery();

                    if (existing.RiderId.HasValue)
                    {
                        ReleaseRider(conn, tx, existing.RiderId.Value);
                    }
                }
                else
                {
                    const string packSql = @"
                        UPDATE Orders
                        SET Status = @status
                        WHERE OrderId = @orderId;";

                    using SqlCommand cmd = CreateCommand(packSql, conn, tx);
                    cmd.Parameters.AddWithValue("@status", normalizedTarget);
                    cmd.Parameters.AddWithValue("@orderId", orderId);
                    cmd.ExecuteNonQuery();
                }

                Order updated = GetOrderById(conn, tx, orderId);
                tx.Commit();
                return updated;
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }

        public Order CancelOrder(int orderId)
        {
            using SqlConnection conn = DbConnectionUtil.GetConnection();
            using SqlTransaction tx = conn.BeginTransaction();

            try
            {
                Order existing = GetOrderByIdForUpdate(conn, tx, orderId);

                if (existing.Status != "Placed" && existing.Status != "Packed")
                {
                    throw new InvalidOrderStateException(
                        $"Order {orderId} cannot be cancelled in '{existing.Status}' status. Only 'Placed' or 'Packed' orders can be cancelled.");
                }

                const string selectItemsSql = @"
                    SELECT BatchId, Quantity
                    FROM OrderItems
                    WHERE OrderId = @orderId;";

                List<(int BatchId, int Quantity)> itemsToRestore = new();
                using (SqlCommand selectCmd = CreateCommand(selectItemsSql, conn, tx))
                {
                    selectCmd.Parameters.AddWithValue("@orderId", orderId);
                    using SqlDataReader reader = selectCmd.ExecuteReader();
                    while (reader.Read())
                    {
                        itemsToRestore.Add((GetInt(reader, "BatchId"), GetInt(reader, "Quantity")));
                    }
                }

                const string restoreSql = @"
                    UPDATE StockBatches
                    SET QuantityAvailable = QuantityAvailable + @qty
                    WHERE BatchId = @batchId;";

                foreach ((int batchId, int quantity) in itemsToRestore)
                {
                    using SqlCommand restoreCmd = CreateCommand(restoreSql, conn, tx);
                    restoreCmd.Parameters.AddWithValue("@qty", quantity);
                    restoreCmd.Parameters.AddWithValue("@batchId", batchId);
                    restoreCmd.ExecuteNonQuery();
                }

                const string cancelSql = @"
                    UPDATE Orders
                    SET Status = N'Cancelled'
                    WHERE OrderId = @orderId;";

                using (SqlCommand cancelCmd = CreateCommand(cancelSql, conn, tx))
                {
                    cancelCmd.Parameters.AddWithValue("@orderId", orderId);
                    cancelCmd.ExecuteNonQuery();
                }

                Order cancelled = GetOrderById(conn, tx, orderId);
                tx.Commit();
                return cancelled;
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }

        public List<RestockSuggestion> GetRestockSuggestions()
        {
            const string sql = @"
                SELECT
                    v.StoreId,
                    v.StoreName,
                    v.ProductId,
                    v.ProductName,
                    v.ReorderLevel,
                    v.ValidStockQuantity,
                    COALESCE(s.UnitsSoldLast30Days, 0) AS UnitsSoldLast30Days
                FROM vw_StoreInventorySummary v
                LEFT JOIN (
                    SELECT
                        o.StoreId,
                        oi.ProductId,
                        SUM(oi.Quantity) AS UnitsSoldLast30Days
                    FROM Orders o
                    INNER JOIN OrderItems oi ON o.OrderId = oi.OrderId
                    WHERE o.Status <> N'Cancelled'
                      AND o.OrderDate >= DATEADD(DAY, -30, GETDATE())
                    GROUP BY o.StoreId, oi.ProductId
                ) s ON v.StoreId = s.StoreId AND v.ProductId = s.ProductId
                WHERE v.ValidStockQuantity < v.ReorderLevel
                ORDER BY v.StoreId ASC, (v.ReorderLevel - v.ValidStockQuantity) DESC;";

            List<RestockSuggestion> suggestions = new();
            using SqlConnection conn = DbConnectionUtil.GetConnection();
            using SqlCommand cmd = CreateCommand(sql, conn);
            using SqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                int reorderLevel = GetInt(reader, "ReorderLevel");
                int validStock = GetInt(reader, "ValidStockQuantity");
                int sold30 = GetInt(reader, "UnitsSoldLast30Days");
                decimal avgDailySales = Math.Round(sold30 / 30.0m, 2);
                int deficit = reorderLevel - validStock;
                int projectedBuffer = (int)Math.Ceiling(avgDailySales * RestockTargetDays);
                int suggestedQty = Math.Max(deficit, deficit + projectedBuffer);

                suggestions.Add(new RestockSuggestion(
                    GetInt(reader, "StoreId"),
                    GetString(reader, "StoreName"),
                    GetInt(reader, "ProductId"),
                    GetString(reader, "ProductName"),
                    reorderLevel,
                    validStock,
                    sold30,
                    avgDailySales,
                    suggestedQty));
            }

            return suggestions;
        }

        public List<LowStockReportItem> GetLowStockReport()
        {
            const string sql = @"
                SELECT
                    ds.StoreId,
                    ds.StoreName,
                    ds.City,
                    p.ProductId,
                    p.ProductName,
                    p.Category,
                    p.ReorderLevel,
                    COALESCE(SUM(CASE WHEN sb.ExpiryDate > CAST(GETDATE() AS DATE) THEN sb.QuantityAvailable ELSE 0 END), 0) AS ValidStockQuantity,
                    (p.ReorderLevel - COALESCE(SUM(CASE WHEN sb.ExpiryDate > CAST(GETDATE() AS DATE) THEN sb.QuantityAvailable ELSE 0 END), 0)) AS DeficitQuantity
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
                    p.ReorderLevel
                HAVING COALESCE(SUM(CASE WHEN sb.ExpiryDate > CAST(GETDATE() AS DATE) THEN sb.QuantityAvailable ELSE 0 END), 0) < p.ReorderLevel
                ORDER BY ds.StoreId ASC, DeficitQuantity DESC;";

            List<LowStockReportItem> rows = new();
            using SqlConnection conn = DbConnectionUtil.GetConnection();
            using SqlCommand cmd = CreateCommand(sql, conn);
            using SqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                rows.Add(new LowStockReportItem(
                    GetInt(reader, "StoreId"),
                    GetString(reader, "StoreName"),
                    GetString(reader, "City"),
                    GetInt(reader, "ProductId"),
                    GetString(reader, "ProductName"),
                    GetString(reader, "Category"),
                    GetInt(reader, "ReorderLevel"),
                    GetInt(reader, "ValidStockQuantity"),
                    GetInt(reader, "DeficitQuantity")));
            }

            return rows;
        }

        public List<ExpiredStockReportItem> GetExpiredStockReport()
        {
            const string sql = @"
                SELECT
                    ds.StoreId,
                    ds.StoreName,
                    ds.City,
                    p.ProductId,
                    p.ProductName,
                    SUM(sb.QuantityAvailable) AS ExpiredUnits,
                    SUM(sb.QuantityAvailable * sb.UnitCost) AS ExpiredStockValue
                FROM StockBatches sb
                INNER JOIN DarkStores ds ON sb.StoreId = ds.StoreId
                INNER JOIN Products p ON sb.ProductId = p.ProductId
                WHERE sb.ExpiryDate <= CAST(GETDATE() AS DATE)
                GROUP BY
                    ds.StoreId,
                    ds.StoreName,
                    ds.City,
                    p.ProductId,
                    p.ProductName
                ORDER BY ExpiredStockValue DESC;";

            List<ExpiredStockReportItem> rows = new();
            using SqlConnection conn = DbConnectionUtil.GetConnection();
            using SqlCommand cmd = CreateCommand(sql, conn);
            using SqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                rows.Add(new ExpiredStockReportItem(
                    GetInt(reader, "StoreId"),
                    GetString(reader, "StoreName"),
                    GetString(reader, "City"),
                    GetInt(reader, "ProductId"),
                    GetString(reader, "ProductName"),
                    GetInt(reader, "ExpiredUnits"),
                    GetDecimal(reader, "ExpiredStockValue")));
            }

            return rows;
        }

        public List<BestSellingProductReportItem> GetBestSellingProductsReport()
        {
            const string sql = @"
                SELECT
                    ds.StoreId,
                    ds.StoreName,
                    ds.City,
                    p.ProductId,
                    p.ProductName,
                    p.Category,
                    SUM(oi.Quantity) AS TotalUnitsSold,
                    SUM(oi.LineTotal) AS TotalRevenue
                FROM Orders o
                INNER JOIN OrderItems oi ON o.OrderId = oi.OrderId
                INNER JOIN DarkStores ds ON o.StoreId = ds.StoreId
                INNER JOIN Products p ON oi.ProductId = p.ProductId
                WHERE o.Status <> N'Cancelled'
                GROUP BY
                    ds.StoreId,
                    ds.StoreName,
                    ds.City,
                    p.ProductId,
                    p.ProductName,
                    p.Category
                ORDER BY ds.StoreId ASC, TotalUnitsSold DESC, TotalRevenue DESC;";

            List<BestSellingProductReportItem> rows = new();
            using SqlConnection conn = DbConnectionUtil.GetConnection();
            using SqlCommand cmd = CreateCommand(sql, conn);
            using SqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                rows.Add(new BestSellingProductReportItem(
                    GetInt(reader, "StoreId"),
                    GetString(reader, "StoreName"),
                    GetString(reader, "City"),
                    GetInt(reader, "ProductId"),
                    GetString(reader, "ProductName"),
                    GetString(reader, "Category"),
                    GetInt(reader, "TotalUnitsSold"),
                    GetDecimal(reader, "TotalRevenue")));
            }

            return rows;
        }

        private static SqlCommand CreateCommand(string sql, SqlConnection conn, SqlTransaction? tx = null)
        {
            SqlCommand cmd = new(sql, conn, tx);
            cmd.CommandTimeout = DbPropertyReader.GetCommandTimeoutSeconds();
            return cmd;
        }

        private static void EnsureCustomerExists(SqlConnection conn, SqlTransaction tx, int customerId)
        {
            const string sql = "SELECT COUNT(*) FROM Customers WHERE CustomerId = @customerId;";
            using SqlCommand cmd = CreateCommand(sql, conn, tx);
            cmd.Parameters.AddWithValue("@customerId", customerId);
            int count = Convert.ToInt32(cmd.ExecuteScalar());
            if (count == 0)
            {
                throw new EntityNotFoundException($"Customer with ID {customerId} was not found.");
            }
        }

        private static void EnsureStoreExists(SqlConnection conn, SqlTransaction? tx, int storeId)
        {
            const string sql = "SELECT COUNT(*) FROM DarkStores WHERE StoreId = @storeId;";
            using SqlCommand cmd = CreateCommand(sql, conn, tx);
            cmd.Parameters.AddWithValue("@storeId", storeId);
            int count = Convert.ToInt32(cmd.ExecuteScalar());
            if (count == 0)
            {
                throw new EntityNotFoundException($"DarkStore with ID {storeId} was not found.");
            }
        }

        private static void EnsureActiveStoreExists(SqlConnection conn, SqlTransaction tx, int storeId)
        {
            const string sql = "SELECT IsActive FROM DarkStores WHERE StoreId = @storeId;";
            using SqlCommand cmd = CreateCommand(sql, conn, tx);
            cmd.Parameters.AddWithValue("@storeId", storeId);
            object? result = cmd.ExecuteScalar();
            if (result is null || result == DBNull.Value)
            {
                throw new EntityNotFoundException($"DarkStore with ID {storeId} was not found.");
            }

            if (!Convert.ToBoolean(result))
            {
                throw new QuickCommerceException($"DarkStore {storeId} is currently inactive.");
            }
        }

        private static void EnsureProductExists(SqlConnection conn, SqlTransaction? tx, int productId)
        {
            const string sql = "SELECT COUNT(*) FROM Products WHERE ProductId = @productId;";
            using SqlCommand cmd = CreateCommand(sql, conn, tx);
            cmd.Parameters.AddWithValue("@productId", productId);
            int count = Convert.ToInt32(cmd.ExecuteScalar());
            if (count == 0)
            {
                throw new EntityNotFoundException($"Product with ID {productId} was not found.");
            }
        }

        private static (string ProductName, decimal UnitPrice) GetProductPriceAndName(SqlConnection conn, SqlTransaction tx, int productId)
        {
            const string sql = "SELECT ProductName, UnitPrice FROM Products WHERE ProductId = @productId;";
            using SqlCommand cmd = CreateCommand(sql, conn, tx);
            cmd.Parameters.AddWithValue("@productId", productId);
            using SqlDataReader reader = cmd.ExecuteReader();
            if (!reader.Read())
            {
                throw new EntityNotFoundException($"Product with ID {productId} was not found.");
            }

            return (GetString(reader, "ProductName"), GetDecimal(reader, "UnitPrice"));
        }

        private static List<(int BatchId, int QuantityAvailable)> GetValidFefoBatches(
            SqlConnection conn,
            SqlTransaction tx,
            int storeId,
            int productId)
        {
            const string sql = @"
                SELECT BatchId, QuantityAvailable
                FROM StockBatches WITH (UPDLOCK, ROWLOCK)
                WHERE StoreId = @storeId
                  AND ProductId = @productId
                  AND ExpiryDate > CAST(GETDATE() AS DATE)
                  AND QuantityAvailable > 0
                ORDER BY ExpiryDate ASC, BatchId ASC;";

            List<(int, int)> batches = new();
            using SqlCommand cmd = CreateCommand(sql, conn, tx);
            cmd.Parameters.AddWithValue("@storeId", storeId);
            cmd.Parameters.AddWithValue("@productId", productId);
            using SqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                batches.Add((GetInt(reader, "BatchId"), GetInt(reader, "QuantityAvailable")));
            }

            return batches;
        }

        private static int GetExpiredStockQuantity(SqlConnection conn, SqlTransaction tx, int storeId, int productId)
        {
            const string sql = @"
                SELECT COALESCE(SUM(QuantityAvailable), 0)
                FROM StockBatches
                WHERE StoreId = @storeId
                  AND ProductId = @productId
                  AND ExpiryDate <= CAST(GETDATE() AS DATE)
                  AND QuantityAvailable > 0;";

            using SqlCommand cmd = CreateCommand(sql, conn, tx);
            cmd.Parameters.AddWithValue("@storeId", storeId);
            cmd.Parameters.AddWithValue("@productId", productId);
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        private static void DeductBatchQuantity(SqlConnection conn, SqlTransaction tx, int batchId, int deductQty)
        {
            const string sql = @"
                UPDATE StockBatches
                SET QuantityAvailable = QuantityAvailable - @deductQty
                WHERE BatchId = @batchId;";

            using SqlCommand cmd = CreateCommand(sql, conn, tx);
            cmd.Parameters.AddWithValue("@deductQty", deductQty);
            cmd.Parameters.AddWithValue("@batchId", batchId);
            cmd.ExecuteNonQuery();
        }

        private static (int CouponId, decimal DiscountAmount) ValidateAndResolveCoupon(
            SqlConnection conn,
            SqlTransaction tx,
            string couponCode,
            decimal subTotal)
        {
            const string sql = @"
                SELECT
                    CouponId,
                    DiscountAmount,
                    MinCartValue,
                    IsActive,
                    CAST(CASE WHEN CAST(GETDATE() AS DATE) BETWEEN ValidFrom AND ValidTo THEN 1 ELSE 0 END AS BIT) AS IsWithinDates
                FROM Coupons
                WHERE CouponCode = @couponCode;";

            using SqlCommand cmd = CreateCommand(sql, conn, tx);
            cmd.Parameters.AddWithValue("@couponCode", couponCode);
            using SqlDataReader reader = cmd.ExecuteReader();

            if (!reader.Read())
            {
                throw new InvalidCouponException($"Coupon code '{couponCode}' does not exist.");
            }

            int couponId = GetInt(reader, "CouponId");
            decimal discountAmount = GetDecimal(reader, "DiscountAmount");
            decimal minCartValue = GetDecimal(reader, "MinCartValue");
            bool isActive = GetBool(reader, "IsActive");
            bool isWithinDates = GetBool(reader, "IsWithinDates");

            if (!isActive)
            {
                throw new InvalidCouponException($"Coupon '{couponCode}' is inactive.");
            }

            if (!isWithinDates)
            {
                throw new InvalidCouponException($"Coupon '{couponCode}' is expired or not currently valid.");
            }

            if (subTotal < minCartValue)
            {
                throw new InvalidCouponException(
                    $"Coupon '{couponCode}' requires a minimum cart value of {minCartValue:F2} (current subtotal: {subTotal:F2}).");
            }

            decimal appliedDiscount = Math.Min(discountAmount, subTotal);
            return (couponId, appliedDiscount);
        }

        private static int ClaimNextAvailableRider(SqlConnection conn, SqlTransaction tx)
        {
            const string findSql = @"
                SELECT TOP 1 RiderId
                FROM Riders WITH (UPDLOCK, ROWLOCK)
                WHERE IsAvailable = 1
                ORDER BY RiderId ASC;";

            object? result;
            using (SqlCommand findCmd = CreateCommand(findSql, conn, tx))
            {
                result = findCmd.ExecuteScalar();
            }

            if (result is null || result == DBNull.Value)
            {
                throw new InvalidOrderStateException("No available riders to assign for delivery.");
            }

            int riderId = Convert.ToInt32(result);

            const string updateSql = @"
                UPDATE Riders
                SET IsAvailable = 0
                WHERE RiderId = @riderId;";

            using SqlCommand updateCmd = CreateCommand(updateSql, conn, tx);
            updateCmd.Parameters.AddWithValue("@riderId", riderId);
            updateCmd.ExecuteNonQuery();

            return riderId;
        }

        private static void ReleaseRider(SqlConnection conn, SqlTransaction tx, int riderId)
        {
            const string sql = @"
                UPDATE Riders
                SET IsAvailable = 1
                WHERE RiderId = @riderId;";

            using SqlCommand cmd = CreateCommand(sql, conn, tx);
            cmd.Parameters.AddWithValue("@riderId", riderId);
            cmd.ExecuteNonQuery();
        }

        private static Order GetOrderById(SqlConnection conn, SqlTransaction tx, int orderId)
        {
            const string sql = @"
                SELECT OrderId, CustomerId, StoreId, RiderId, CouponId, OrderDate, Status, SubTotal, DiscountAmount, DeliveryFee, GrandTotal
                FROM Orders
                WHERE OrderId = @orderId;";

            using SqlCommand cmd = CreateCommand(sql, conn, tx);
            cmd.Parameters.AddWithValue("@orderId", orderId);
            using SqlDataReader reader = cmd.ExecuteReader();

            if (!reader.Read())
            {
                throw new EntityNotFoundException($"Order with ID {orderId} was not found.");
            }

            return MapOrder(reader);
        }

        private static Order GetOrderByIdForUpdate(SqlConnection conn, SqlTransaction tx, int orderId)
        {
            const string sql = @"
                SELECT OrderId, CustomerId, StoreId, RiderId, CouponId, OrderDate, Status, SubTotal, DiscountAmount, DeliveryFee, GrandTotal
                FROM Orders WITH (UPDLOCK, ROWLOCK)
                WHERE OrderId = @orderId;";

            using SqlCommand cmd = CreateCommand(sql, conn, tx);
            cmd.Parameters.AddWithValue("@orderId", orderId);
            using SqlDataReader reader = cmd.ExecuteReader();

            if (!reader.Read())
            {
                throw new EntityNotFoundException($"Order with ID {orderId} was not found.");
            }

            return MapOrder(reader);
        }

        private static Order MapOrder(SqlDataReader reader)
        {
            return new Order(
                GetInt(reader, "OrderId"),
                GetInt(reader, "CustomerId"),
                GetInt(reader, "StoreId"),
                GetNullableInt(reader, "RiderId"),
                GetNullableInt(reader, "CouponId"),
                GetDateTime(reader, "OrderDate"),
                GetString(reader, "Status"),
                GetDecimal(reader, "SubTotal"),
                GetDecimal(reader, "DiscountAmount"),
                GetDecimal(reader, "DeliveryFee"),
                GetDecimal(reader, "GrandTotal"));
        }

        private static int GetInt(SqlDataReader reader, string column) =>
            reader.GetInt32(reader.GetOrdinal(column));

        private static int? GetNullableInt(SqlDataReader reader, string column)
        {
            int ordinal = reader.GetOrdinal(column);
            return reader.IsDBNull(ordinal) ? null : reader.GetInt32(ordinal);
        }

        private static string GetString(SqlDataReader reader, string column) =>
            reader.GetString(reader.GetOrdinal(column));

        private static decimal GetDecimal(SqlDataReader reader, string column) =>
            reader.GetDecimal(reader.GetOrdinal(column));

        private static bool GetBool(SqlDataReader reader, string column) =>
            reader.GetBoolean(reader.GetOrdinal(column));

        private static DateTime GetDateTime(SqlDataReader reader, string column) =>
            reader.GetDateTime(reader.GetOrdinal(column));
    }
}
