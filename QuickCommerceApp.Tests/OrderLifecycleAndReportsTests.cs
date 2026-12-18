using NUnit.Framework;
using QuickCommerceApp.Dao;
using QuickCommerceApp.Entity;
using QuickCommerceApp.Exceptions;
using QuickCommerceApp.Tests.Helpers;

namespace QuickCommerceApp.Tests
{
    [TestFixture]
    public class OrderLifecycleAndReportsTests : TestDataHelper
    {
        [Test]
        public void TC05_CoreLogic_OrderLifecycleTransitionsSucceed()
        {
            int storeId = CreateTestStore();
            int productId = CreateTestProduct(unitPrice: 150.00m, reorderLevel: 5);
            CreateTestValidBatch(storeId, productId, quantity: 10, unitCost: 90.00m, daysUntilExpiry: 15);

            Order placed = PlaceTrackedOrder(
                SeedCustomerId,
                storeId,
                new List<CartItemRequest> { new(productId, 2) },
                couponCode: null);
            Assert.That(placed.Status, Is.EqualTo("Placed"));
            Assert.That(placed.RiderId, Is.Null);

            // Invalid jump: Placed -> Delivered must fail.
            Assert.Throws<InvalidOrderStateException>(() => Service.UpdateOrderStatus(placed.OrderId, "Delivered"));

            Order packed = Service.UpdateOrderStatus(placed.OrderId, "Packed");
            Assert.That(packed.Status, Is.EqualTo("Packed"));
            Assert.That(packed.RiderId, Is.Null);

            Order outForDelivery = Service.UpdateOrderStatus(placed.OrderId, "OutForDelivery");
            Assert.That(outForDelivery.Status, Is.EqualTo("OutForDelivery"));
            Assert.That(outForDelivery.RiderId, Is.Not.Null);

            int assignedRiderId = outForDelivery.RiderId!.Value;
            Rider? busyRider = Service.GetAllRiders().FirstOrDefault(r => r.RiderId == assignedRiderId);
            Assert.That(busyRider, Is.Not.Null);
            Assert.That(busyRider!.IsAvailable, Is.False);

            Order delivered = Service.UpdateOrderStatus(placed.OrderId, "Delivered");
            Assert.That(delivered.Status, Is.EqualTo("Delivered"));
            Assert.That(delivered.RiderId, Is.EqualTo(assignedRiderId));

            Rider? releasedRider = Service.GetAllRiders().FirstOrDefault(r => r.RiderId == assignedRiderId);
            Assert.That(releasedRider, Is.Not.Null);
            Assert.That(releasedRider!.IsAvailable, Is.True);

            // Invalid transition after Delivered.
            Assert.Throws<InvalidOrderStateException>(() => Service.UpdateOrderStatus(placed.OrderId, "Packed"));
        }

        [Test]
        public void TC05_CoreLogic_DecimalTotalCalculationAccuracy()
        {
            int storeId = CreateTestStore();
            int productAId = CreateTestProduct(unitPrice: 125.50m, reorderLevel: 5);
            int productBId = CreateTestProduct(unitPrice: 199.75m, reorderLevel: 5);

            CreateTestValidBatch(storeId, productAId, quantity: 20, unitCost: 80.00m, daysUntilExpiry: 20);
            CreateTestValidBatch(storeId, productBId, quantity: 20, unitCost: 130.00m, daysUntilExpiry: 20);

            // Combination 1: Below 500.00 free delivery threshold with WELCOME30 (MinCart 150.00, Discount 30.00).
            // SubTotal = 2 * 125.50 = 251.00; DeliveryFee = 25.00; GrandTotal = 251.00 - 30.00 + 25.00 = 246.00.
            Order order1 = PlaceTrackedOrder(
                SeedCustomerId,
                storeId,
                new List<CartItemRequest> { new(productAId, 2) },
                couponCode: "WELCOME30");

            Assert.That(order1.SubTotal, Is.EqualTo(251.00m));
            Assert.That(order1.DiscountAmount, Is.EqualTo(30.00m));
            Assert.That(order1.DeliveryFee, Is.EqualTo(25.00m));
            Assert.That(order1.GrandTotal, Is.EqualTo(246.00m));

            // Combination 2: Above 500.00 free delivery threshold with FRESH100 (MinCart 600.00, Discount 100.00).
            // SubTotal = (2 * 125.50) + (2 * 199.75) = 251.00 + 399.50 = 650.50; DeliveryFee = 0.00; GrandTotal = 550.50.
            Order order2 = PlaceTrackedOrder(
                SeedCustomerId,
                storeId,
                new List<CartItemRequest> { new(productAId, 2), new(productBId, 2) },
                couponCode: "FRESH100");

            Assert.That(order2.SubTotal, Is.EqualTo(650.50m));
            Assert.That(order2.DiscountAmount, Is.EqualTo(100.00m));
            Assert.That(order2.DeliveryFee, Is.EqualTo(0.00m));
            Assert.That(order2.GrandTotal, Is.EqualTo(550.50m));
        }

        [Test]
        public void TC06_Reports_R1LowStockReturnsExpectedResults()
        {
            int storeId = CreateTestStore();
            int productId = CreateTestProduct(unitPrice: 65.00m, reorderLevel: 25);
            CreateTestValidBatch(storeId, productId, quantity: 7, unitCost: 40.00m, daysUntilExpiry: 15);

            List<LowStockReportItem> report = Service.GetLowStockReport();

            Assert.That(report, Is.Not.Empty);
            Assert.That(report.All(r => r.ValidStockQuantity < r.ReorderLevel), Is.True);
            Assert.That(report.All(r => r.DeficitQuantity == r.ReorderLevel - r.ValidStockQuantity), Is.True);

            LowStockReportItem? testRow = report.FirstOrDefault(r => r.StoreId == storeId && r.ProductId == productId);
            Assert.That(testRow, Is.Not.Null);
            Assert.That(testRow!.ValidStockQuantity, Is.EqualTo(7));
            Assert.That(testRow.ReorderLevel, Is.EqualTo(25));
            Assert.That(testRow.DeficitQuantity, Is.EqualTo(18));
        }

        [Test]
        public void TC06_Reports_R2ExpiredStockValueReturnsExpectedResults()
        {
            List<ExpiredStockReportItem> report = Service.GetExpiredStockReport();

            Assert.That(report, Is.Not.Empty);
            Assert.That(report.Sum(r => r.ExpiredUnits), Is.GreaterThan(0));
            Assert.That(report.Sum(r => r.ExpiredStockValue), Is.GreaterThan(0m));
        }

        [Test]
        public void TC06_Reports_R3BestSellingProductsReturnsExpectedResults()
        {
            List<BestSellingProductReportItem> report = Service.GetBestSellingProductsReport();

            Assert.That(report, Is.Not.Empty);
            Assert.That(report.All(r => r.TotalUnitsSold > 0), Is.True);
            Assert.That(report.All(r => r.TotalRevenue > 0m), Is.True);
        }

        [Test]
        public void TC05_Boundary_DeliveryFeeThresholdExactAndOneCentBelow()
        {
            int storeId = CreateTestStore();
            int belowThresholdProductId = CreateTestProduct(unitPrice: 499.99m, reorderLevel: 5);
            int exactThresholdProductId = CreateTestProduct(unitPrice: 500.00m, reorderLevel: 5);

            CreateTestValidBatch(storeId, belowThresholdProductId, quantity: 5, unitCost: 300.00m, daysUntilExpiry: 15);
            CreateTestValidBatch(storeId, exactThresholdProductId, quantity: 5, unitCost: 300.00m, daysUntilExpiry: 15);

            // Boundary: 499.99m (0.01m below 500.00m) incurs 25.00m delivery fee.
            Order belowOrder = PlaceTrackedOrder(
                SeedCustomerId,
                storeId,
                new List<CartItemRequest> { new(belowThresholdProductId, 1) },
                couponCode: null);

            Assert.That(belowOrder.SubTotal, Is.EqualTo(499.99m));
            Assert.That(belowOrder.DeliveryFee, Is.EqualTo(25.00m));
            Assert.That(belowOrder.GrandTotal, Is.EqualTo(524.99m));

            // Boundary: 500.00m (exact threshold) receives free delivery (0.00m).
            Order exactOrder = PlaceTrackedOrder(
                SeedCustomerId,
                storeId,
                new List<CartItemRequest> { new(exactThresholdProductId, 1) },
                couponCode: null);

            Assert.That(exactOrder.SubTotal, Is.EqualTo(500.00m));
            Assert.That(exactOrder.DeliveryFee, Is.EqualTo(0.00m));
            Assert.That(exactOrder.GrandTotal, Is.EqualTo(500.00m));
        }

        [Test]
        public void TC05_Negative_InvalidTransitionsAndNonCancellableStates()
        {
            int storeId = CreateTestStore();
            int productId = CreateTestProduct(unitPrice: 120.00m, reorderLevel: 5);
            int batchId = CreateTestValidBatch(storeId, productId, quantity: 10, unitCost: 70.00m, daysUntilExpiry: 15);

            // 1. Packed order CAN be cancelled and restores stock.
            Order packedToCancel = PlaceTrackedOrder(
                SeedCustomerId,
                storeId,
                new List<CartItemRequest> { new(productId, 3) },
                couponCode: null);
            Service.UpdateOrderStatus(packedToCancel.OrderId, "Packed");

            // Invalid empty status and backward transition Packed -> Placed.
            Assert.Throws<InvalidOrderStateException>(() => Service.UpdateOrderStatus(packedToCancel.OrderId, "   "));
            Assert.Throws<InvalidOrderStateException>(() => Service.UpdateOrderStatus(packedToCancel.OrderId, "Placed"));

            Order cancelledPacked = Service.CancelOrder(packedToCancel.OrderId);
            Assert.That(cancelledPacked.Status, Is.EqualTo("Cancelled"));
            Assert.That(GetBatchQuantity(batchId), Is.EqualTo(10));

            // Cancelling an already Cancelled order must fail.
            Assert.Throws<InvalidOrderStateException>(() => Service.CancelOrder(packedToCancel.OrderId));

            // 2. OutForDelivery & Delivered orders cannot be cancelled or moved backward.
            Order activeOrder = PlaceTrackedOrder(
                SeedCustomerId,
                storeId,
                new List<CartItemRequest> { new(productId, 2) },
                couponCode: null);
            Service.UpdateOrderStatus(activeOrder.OrderId, "Packed");
            Service.UpdateOrderStatus(activeOrder.OrderId, "OutForDelivery");

            Assert.Throws<InvalidOrderStateException>(() => Service.UpdateOrderStatus(activeOrder.OrderId, "Packed"));
            Assert.Throws<InvalidOrderStateException>(() => Service.CancelOrder(activeOrder.OrderId));

            Service.UpdateOrderStatus(activeOrder.OrderId, "Delivered");
            Assert.Throws<InvalidOrderStateException>(() => Service.UpdateOrderStatus(activeOrder.OrderId, "Placed"));
            Assert.Throws<InvalidOrderStateException>(() => Service.CancelOrder(activeOrder.OrderId));

            // 3. No available riders prevents OutForDelivery transition.
            Order packedNoRider = PlaceTrackedOrder(
                SeedCustomerId,
                storeId,
                new List<CartItemRequest> { new(productId, 1) },
                couponCode: null);
            Service.UpdateOrderStatus(packedNoRider.OrderId, "Packed");
            SetAllRidersAvailability(false);

            Assert.Throws<InvalidOrderStateException>(() => Service.UpdateOrderStatus(packedNoRider.OrderId, "OutForDelivery"));
        }
    }
}
