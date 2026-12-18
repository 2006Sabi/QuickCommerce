using Microsoft.Data.SqlClient;
using NUnit.Framework;
using QuickCommerceApp.Dao;
using QuickCommerceApp.Entity;
using QuickCommerceApp.Util;

namespace QuickCommerceApp.Tests.Helpers
{
    /// <summary>
    /// Base fixture providing isolated test data creation, entity tracking,
    /// rider state snapshots, and reverse foreign-key cleanup in TearDown.
    /// </summary>
    public abstract class TestDataHelper
    {
        protected IDarkStoreService Service { get; private set; } = null!;
        protected int SeedCustomerId { get; private set; }

        private readonly List<int> _createdOrderIds = new();
        private readonly List<int> _createdBatchIds = new();
        private readonly List<int> _createdProductIds = new();
        private readonly List<int> _createdStoreIds = new();
        private readonly List<int> _createdCouponIds = new();
        private readonly Dictionary<int, bool> _originalRiderAvailability = new();

        [SetUp]
        public void SetUp()
        {
            Service = new DarkStoreServiceImpl();
            _createdOrderIds.Clear();
            _createdBatchIds.Clear();
            _createdProductIds.Clear();
            _createdStoreIds.Clear();
            _createdCouponIds.Clear();
            _originalRiderAvailability.Clear();

            List<Customer> customers = Service.GetAllCustomers();
            Assert.That(customers, Is.Not.Empty, "Seed data must contain at least one customer.");
            SeedCustomerId = customers[0].CustomerId;

            foreach (Rider rider in Service.GetAllRiders())
            {
                _originalRiderAvailability[rider.RiderId] = rider.IsAvailable;
            }
        }

        [TearDown]
        public void TearDown()
        {
            using SqlConnection conn = DbConnectionUtil.GetConnection();
            using SqlTransaction tx = conn.BeginTransaction();

            try
            {
                // Restore rider availability to pre-test state before removing orders.
                foreach ((int riderId, bool wasAvailable) in _originalRiderAvailability)
                {
                    using SqlCommand riderCmd = new(
                        "UPDATE Riders SET IsAvailable = @isAvailable WHERE RiderId = @riderId;",
                        conn,
                        tx);
                    riderCmd.Parameters.AddWithValue("@isAvailable", wasAvailable);
                    riderCmd.Parameters.AddWithValue("@riderId", riderId);
                    riderCmd.ExecuteNonQuery();
                }

                // Delete in reverse foreign-key dependency order:
                // OrderItems -> Orders -> Coupons -> StockBatches -> Products -> DarkStores.
                foreach (int orderId in _createdOrderIds.Distinct())
                {
                    ExecuteDeleteById(conn, tx, "DELETE FROM OrderItems WHERE OrderId = @id;", orderId);
                    ExecuteDeleteById(conn, tx, "DELETE FROM Orders WHERE OrderId = @id;", orderId);
                }

                foreach (int couponId in _createdCouponIds.Distinct())
                {
                    ExecuteDeleteById(conn, tx, "DELETE FROM Coupons WHERE CouponId = @id;", couponId);
                }

                foreach (int batchId in _createdBatchIds.Distinct())
                {
                    ExecuteDeleteById(conn, tx, "DELETE FROM StockBatches WHERE BatchId = @id;", batchId);
                }

                foreach (int productId in _createdProductIds.Distinct())
                {
                    ExecuteDeleteById(conn, tx, "DELETE FROM Products WHERE ProductId = @id;", productId);
                }

                foreach (int storeId in _createdStoreIds.Distinct())
                {
                    ExecuteDeleteById(conn, tx, "DELETE FROM DarkStores WHERE StoreId = @id;", storeId);
                }

                tx.Commit();
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }

        protected int CreateTestStore(bool isActive = true)
        {
            string suffix = Guid.NewGuid().ToString("N")[..8];
            DarkStore store = new(0, $"TestStore_{suffix}", "Bengaluru", $"Test Address {suffix}", isActive);
            int storeId = Service.AddDarkStore(store);
            _createdStoreIds.Add(storeId);
            return storeId;
        }

        protected int CreateTestProduct(decimal unitPrice, int reorderLevel)
        {
            string suffix = Guid.NewGuid().ToString("N")[..8];
            Product product = new(0, $"TestProduct_{suffix}", "Dairy", unitPrice, reorderLevel);
            int productId = Service.AddProduct(product);
            _createdProductIds.Add(productId);
            return productId;
        }

        protected int CreateTestValidBatch(int storeId, int productId, int quantity, decimal unitCost, int daysUntilExpiry)
        {
            StockBatch batch = new(
                0,
                storeId,
                productId,
                quantity,
                unitCost,
                DateTime.Today.AddDays(daysUntilExpiry),
                DateTime.Today);

            int batchId = Service.AddStockBatch(batch);
            _createdBatchIds.Add(batchId);
            return batchId;
        }

        protected int InsertBatchDirectly(
            int storeId,
            int productId,
            int quantity,
            decimal unitCost,
            DateTime expiryDate,
            DateTime receivedDate)
        {
            const string sql = @"
                INSERT INTO StockBatches (StoreId, ProductId, QuantityAvailable, UnitCost, ExpiryDate, ReceivedDate)
                VALUES (@storeId, @productId, @qty, @cost, @expiryDate, @receivedDate);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using SqlConnection conn = DbConnectionUtil.GetConnection();
            using SqlCommand cmd = new(sql, conn);
            cmd.Parameters.AddWithValue("@storeId", storeId);
            cmd.Parameters.AddWithValue("@productId", productId);
            cmd.Parameters.AddWithValue("@qty", quantity);
            cmd.Parameters.AddWithValue("@cost", unitCost);
            cmd.Parameters.AddWithValue("@expiryDate", expiryDate.Date);
            cmd.Parameters.AddWithValue("@receivedDate", receivedDate.Date);

            int batchId = Convert.ToInt32(cmd.ExecuteScalar());
            _createdBatchIds.Add(batchId);
            return batchId;
        }

        protected string CreateTestCoupon(
            decimal discountAmount,
            decimal minCartValue,
            DateTime validFrom,
            DateTime validTo,
            bool isActive = true)
        {
            string code = $"TST_{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
            const string sql = @"
                INSERT INTO Coupons (CouponCode, DiscountAmount, MinCartValue, ValidFrom, ValidTo, IsActive)
                VALUES (@code, @discount, @minCart, @validFrom, @validTo, @isActive);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using SqlConnection conn = DbConnectionUtil.GetConnection();
            using SqlCommand cmd = new(sql, conn);
            cmd.Parameters.AddWithValue("@code", code);
            cmd.Parameters.AddWithValue("@discount", discountAmount);
            cmd.Parameters.AddWithValue("@minCart", minCartValue);
            cmd.Parameters.AddWithValue("@validFrom", validFrom.Date);
            cmd.Parameters.AddWithValue("@validTo", validTo.Date);
            cmd.Parameters.AddWithValue("@isActive", isActive);

            int couponId = Convert.ToInt32(cmd.ExecuteScalar());
            _createdCouponIds.Add(couponId);
            return code;
        }

        protected static void SetAllRidersAvailability(bool isAvailable)
        {
            using SqlConnection conn = DbConnectionUtil.GetConnection();
            using SqlCommand cmd = new("UPDATE Riders SET IsAvailable = @isAvailable;", conn);
            cmd.Parameters.AddWithValue("@isAvailable", isAvailable);
            cmd.ExecuteNonQuery();
        }

        protected Order PlaceTrackedOrder(int customerId, int storeId, List<CartItemRequest> items, string? couponCode)
        {
            Order order = Service.PlaceOrder(customerId, storeId, items, couponCode);
            _createdOrderIds.Add(order.OrderId);
            return order;
        }

        protected static int GetBatchQuantity(int batchId)
        {
            const string sql = "SELECT QuantityAvailable FROM StockBatches WHERE BatchId = @batchId;";
            using SqlConnection conn = DbConnectionUtil.GetConnection();
            using SqlCommand cmd = new(sql, conn);
            cmd.Parameters.AddWithValue("@batchId", batchId);
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        private static void ExecuteDeleteById(SqlConnection conn, SqlTransaction tx, string sql, int id)
        {
            using SqlCommand cmd = new(sql, conn, tx);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
        }
    }
}
