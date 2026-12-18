using NUnit.Framework;
using QuickCommerceApp.Dao;
using QuickCommerceApp.Entity;
using QuickCommerceApp.Exceptions;
using QuickCommerceApp.Tests.Helpers;

namespace QuickCommerceApp.Tests
{
    [TestFixture]
    public class ExceptionAndDemoScenariosTests : TestDataHelper
    {
        [Test]
        public void TC07_Exceptions_NonExistentIdThrowsEntityNotFoundException()
        {
            const int nonExistentId = 999999;
            int storeId = CreateTestStore();
            int productId = CreateTestProduct(unitPrice: 50.00m, reorderLevel: 5);

            Assert.Throws<EntityNotFoundException>(() =>
                Service.PlaceOrder(nonExistentId, storeId, new List<CartItemRequest> { new(productId, 1) }, null));

            Assert.Throws<EntityNotFoundException>(() =>
                Service.PlaceOrder(SeedCustomerId, nonExistentId, new List<CartItemRequest> { new(productId, 1) }, null));

            Assert.Throws<EntityNotFoundException>(() =>
                Service.PlaceOrder(SeedCustomerId, storeId, new List<CartItemRequest> { new(nonExistentId, 1) }, null));

            Assert.Throws<EntityNotFoundException>(() =>
                Service.UpdateOrderStatus(nonExistentId, "Packed"));

            Assert.Throws<EntityNotFoundException>(() =>
                Service.CancelOrder(nonExistentId));
        }

        [Test]
        public void TC08_Validation_InvalidOrEmptyInputRejected()
        {
            int storeId = CreateTestStore();
            int productId = CreateTestProduct(unitPrice: 50.00m, reorderLevel: 5);

            Assert.Throws<QuickCommerceException>(() =>
                Service.AddDarkStore(new DarkStore(0, "", "Bengaluru", "12th Main", true)));

            Assert.Throws<QuickCommerceException>(() =>
                Service.AddProduct(new Product(0, "", "Dairy", 50.00m, 5)));

            Assert.Throws<QuickCommerceException>(() =>
                Service.AddProduct(new Product(0, "Invalid Price Item", "Dairy", -10.00m, 5)));

            Assert.Throws<QuickCommerceException>(() =>
                Service.AddStockBatch(new StockBatch(0, storeId, productId, 0, 20.00m, DateTime.Today.AddDays(5), DateTime.Today)));

            Assert.Throws<QuickCommerceException>(() =>
                Service.AddStockBatch(new StockBatch(0, storeId, productId, -5, 20.00m, DateTime.Today.AddDays(5), DateTime.Today)));

            Assert.Throws<QuickCommerceException>(() =>
                Service.PlaceOrder(SeedCustomerId, storeId, new List<CartItemRequest>(), null));

            Assert.Throws<QuickCommerceException>(() =>
                Service.PlaceOrder(SeedCustomerId, storeId, new List<CartItemRequest> { new(productId, 0) }, null));

            Assert.Throws<QuickCommerceException>(() =>
                Service.PlaceOrder(SeedCustomerId, storeId, new List<CartItemRequest> { new(productId, -3) }, null));
        }

        [Test]
        public void DemoA1_EndToEnd_FefoAndExpiredBatchSkip()
        {
            int storeId = CreateTestStore();
            int productId = CreateTestProduct(unitPrice: 68.00m, reorderLevel: 20);

            int expiredBatchId = InsertBatchDirectly(
                storeId,
                productId,
                quantity: 12,
                unitCost: 45.00m,
                expiryDate: DateTime.Today.AddDays(-2),
                receivedDate: DateTime.Today.AddDays(-10));

            int validBatch1Id = CreateTestValidBatch(storeId, productId, quantity: 8, unitCost: 48.00m, daysUntilExpiry: 2);
            int validBatch2Id = CreateTestValidBatch(storeId, productId, quantity: 15, unitCost: 49.00m, daysUntilExpiry: 7);

            // Order 11 units: skips expired batch (12), drains batch 1 (8), and partially drains batch 2 (3 of 15).
            Order order = PlaceTrackedOrder(
                SeedCustomerId,
                storeId,
                new List<CartItemRequest> { new(productId, 11) },
                couponCode: "WELCOME30");

            Assert.That(order.Status, Is.EqualTo("Placed"));
            Assert.That(order.SubTotal, Is.EqualTo(748.00m));
            Assert.That(order.DiscountAmount, Is.EqualTo(30.00m));
            Assert.That(order.DeliveryFee, Is.EqualTo(0.00m));
            Assert.That(order.GrandTotal, Is.EqualTo(718.00m));

            Assert.That(GetBatchQuantity(expiredBatchId), Is.EqualTo(12));
            Assert.That(GetBatchQuantity(validBatch1Id), Is.EqualTo(0));
            Assert.That(GetBatchQuantity(validBatch2Id), Is.EqualTo(12));

            List<OrderItem> items = Service.GetOrderItemsByOrderId(order.OrderId);
            Assert.That(items, Has.Count.EqualTo(2));
            Assert.That(items[0].BatchId, Is.EqualTo(validBatch1Id));
            Assert.That(items[0].Quantity, Is.EqualTo(8));
            Assert.That(items[1].BatchId, Is.EqualTo(validBatch2Id));
            Assert.That(items[1].Quantity, Is.EqualTo(3));
        }

        [Test]
        public void DemoA2_EndToEnd_OverStockRejectionAndCancelRestore()
        {
            int storeId = CreateTestStore();
            int productId = CreateTestProduct(unitPrice: 95.00m, reorderLevel: 5);

            int batch1Id = CreateTestValidBatch(storeId, productId, quantity: 6, unitCost: 60.00m, daysUntilExpiry: 4);
            int batch2Id = CreateTestValidBatch(storeId, productId, quantity: 10, unitCost: 61.00m, daysUntilExpiry: 10);

            int orderCountBefore = Service.GetAllOrders().Count;

            // Over-stock attempt (17 > 16 available) must fail and roll back cleanly.
            Assert.Throws<InsufficientStockException>(() =>
                Service.PlaceOrder(
                    SeedCustomerId,
                    storeId,
                    new List<CartItemRequest> { new(productId, 17) },
                    null));

            Assert.That(GetBatchQuantity(batch1Id), Is.EqualTo(6));
            Assert.That(GetBatchQuantity(batch2Id), Is.EqualTo(10));
            Assert.That(Service.GetAllOrders().Count, Is.EqualTo(orderCountBefore));

            // Place a valid order spanning both batches (8 units = 6 from batch1 + 2 from batch2).
            Order order = PlaceTrackedOrder(
                SeedCustomerId,
                storeId,
                new List<CartItemRequest> { new(productId, 8) },
                couponCode: null);

            Assert.That(GetBatchQuantity(batch1Id), Is.EqualTo(0));
            Assert.That(GetBatchQuantity(batch2Id), Is.EqualTo(8));

            // Cancel order and verify exact batch quantities are restored.
            Order cancelled = Service.CancelOrder(order.OrderId);
            Assert.That(cancelled.Status, Is.EqualTo("Cancelled"));

            Assert.That(GetBatchQuantity(batch1Id), Is.EqualTo(6));
            Assert.That(GetBatchQuantity(batch2Id), Is.EqualTo(10));
        }

        [Test]
        public void FR5_RestockSuggestions_ComputesProjectedReorderQuantity()
        {
            int storeId = CreateTestStore();
            int lowStockProductId = CreateTestProduct(unitPrice: 100.00m, reorderLevel: 25);
            int healthyProductId = CreateTestProduct(unitPrice: 80.00m, reorderLevel: 10);

            CreateTestValidBatch(storeId, lowStockProductId, quantity: 20, unitCost: 60.00m, daysUntilExpiry: 20);
            CreateTestValidBatch(storeId, healthyProductId, quantity: 15, unitCost: 45.00m, daysUntilExpiry: 20);

            // Sell 15 units -> ValidStockQuantity drops to 5 (< ReorderLevel 25, deficit = 20).
            PlaceTrackedOrder(
                SeedCustomerId,
                storeId,
                new List<CartItemRequest> { new(lowStockProductId, 15) },
                couponCode: null);

            // Cancelled order of 3 units must be excluded from 30-day sales velocity and restore stock to 5.
            Order cancelledOrder = PlaceTrackedOrder(
                SeedCustomerId,
                storeId,
                new List<CartItemRequest> { new(lowStockProductId, 3) },
                couponCode: null);
            Service.CancelOrder(cancelledOrder.OrderId);

            List<RestockSuggestion> suggestions = Service.GetRestockSuggestions();

            RestockSuggestion? lowStockRow = suggestions.FirstOrDefault(
                s => s.StoreId == storeId && s.ProductId == lowStockProductId);

            Assert.That(lowStockRow, Is.Not.Null);
            Assert.That(lowStockRow!.ReorderLevel, Is.EqualTo(25));
            Assert.That(lowStockRow.ValidStockQuantity, Is.EqualTo(5));
            Assert.That(lowStockRow.UnitsSoldLast30Days, Is.EqualTo(15));
            Assert.That(lowStockRow.AvgDailySales, Is.EqualTo(0.50m));
            // deficit (20) + ceiling(0.50 * 7 = 3.5 -> 4) = 24
            Assert.That(lowStockRow.SuggestedReorderQuantity, Is.EqualTo(24));

            // Product above reorder level must not appear in restock suggestions.
            Assert.That(
                suggestions.Any(s => s.StoreId == storeId && s.ProductId == healthyProductId),
                Is.False);
        }
    }
}
