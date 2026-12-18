using NUnit.Framework;
using QuickCommerceApp.Dao;
using QuickCommerceApp.Entity;
using QuickCommerceApp.Exceptions;
using QuickCommerceApp.Tests.Helpers;

namespace QuickCommerceApp.Tests
{
    [TestFixture]
    public class BusinessRulesTests : TestDataHelper
    {
        [Test]
        public void TC01_BR1_FefoDeductsEarliestExpiryFirst()
        {
            int storeId = CreateTestStore();
            int productId = CreateTestProduct(unitPrice: 100.00m, reorderLevel: 10);

            int earlierBatchId = CreateTestValidBatch(storeId, productId, quantity: 5, unitCost: 60.00m, daysUntilExpiry: 3);
            int laterBatchId = CreateTestValidBatch(storeId, productId, quantity: 10, unitCost: 62.00m, daysUntilExpiry: 12);

            Order order = PlaceTrackedOrder(
                SeedCustomerId,
                storeId,
                new List<CartItemRequest> { new(productId, 7) },
                couponCode: null);

            List<OrderItem> orderItems = Service.GetOrderItemsByOrderId(order.OrderId);
            Assert.That(orderItems, Has.Count.EqualTo(2));
            Assert.That(orderItems[0].BatchId, Is.EqualTo(earlierBatchId));
            Assert.That(orderItems[0].Quantity, Is.EqualTo(5));
            Assert.That(orderItems[1].BatchId, Is.EqualTo(laterBatchId));
            Assert.That(orderItems[1].Quantity, Is.EqualTo(2));

            Assert.That(GetBatchQuantity(earlierBatchId), Is.EqualTo(0));
            Assert.That(GetBatchQuantity(laterBatchId), Is.EqualTo(8));
        }

        [Test]
        public void TC01_BR1_AddBatchAndVerifyOrderAllocation()
        {
            int storeId = CreateTestStore();
            int productId = CreateTestProduct(unitPrice: 80.00m, reorderLevel: 5);

            // Insert later-expiring batch first to verify ordering is by ExpiryDate, not BatchId.
            int laterBatchId = CreateTestValidBatch(storeId, productId, quantity: 10, unitCost: 50.00m, daysUntilExpiry: 20);
            int earlierBatchId = CreateTestValidBatch(storeId, productId, quantity: 10, unitCost: 48.00m, daysUntilExpiry: 4);

            Order order = PlaceTrackedOrder(
                SeedCustomerId,
                storeId,
                new List<CartItemRequest> { new(productId, 6) },
                couponCode: null);

            List<OrderItem> orderItems = Service.GetOrderItemsByOrderId(order.OrderId);
            Assert.That(orderItems, Has.Count.EqualTo(1));
            Assert.That(orderItems[0].BatchId, Is.EqualTo(earlierBatchId));
            Assert.That(orderItems[0].Quantity, Is.EqualTo(6));

            Assert.That(GetBatchQuantity(earlierBatchId), Is.EqualTo(4));
            Assert.That(GetBatchQuantity(laterBatchId), Is.EqualTo(10));
        }

        [Test]
        public void TC02_BR2_ValidNonExpiredBatchSucceeds()
        {
            int storeId = CreateTestStore();
            int productId = CreateTestProduct(unitPrice: 120.00m, reorderLevel: 5);
            int batchId = CreateTestValidBatch(storeId, productId, quantity: 12, unitCost: 70.00m, daysUntilExpiry: 7);

            Order order = PlaceTrackedOrder(
                SeedCustomerId,
                storeId,
                new List<CartItemRequest> { new(productId, 3) },
                couponCode: null);

            Assert.That(order.OrderId, Is.GreaterThan(0));
            Assert.That(order.Status, Is.EqualTo("Placed"));
            Assert.That(GetBatchQuantity(batchId), Is.EqualTo(9));
        }

        [Test]
        public void TC02_BR2_ExpiredBatchRejectedOrSkipped()
        {
            int storeId = CreateTestStore();
            int productId = CreateTestProduct(unitPrice: 90.00m, reorderLevel: 5);

            StockBatch expiredViaService = new(
                0,
                storeId,
                productId,
                10,
                50.00m,
                DateTime.Today.AddDays(-1),
                DateTime.Today.AddDays(-10));

            Assert.Throws<ExpiredBatchException>(() => Service.AddStockBatch(expiredViaService));

            int expiredBatchId = InsertBatchDirectly(
                storeId,
                productId,
                quantity: 10,
                unitCost: 50.00m,
                expiryDate: DateTime.Today.AddDays(-2),
                receivedDate: DateTime.Today.AddDays(-10));

            Assert.Throws<ExpiredBatchException>(() =>
                Service.PlaceOrder(SeedCustomerId, storeId, new List<CartItemRequest> { new(productId, 2) }, null));

            Assert.That(GetBatchQuantity(expiredBatchId), Is.EqualTo(10));
        }

        [Test]
        public void TC03_BR3_OrderWithinAvailableStockSucceeds()
        {
            int storeId = CreateTestStore();
            int productId = CreateTestProduct(unitPrice: 75.00m, reorderLevel: 5);
            int batchId = CreateTestValidBatch(storeId, productId, quantity: 8, unitCost: 45.00m, daysUntilExpiry: 10);

            Order order = PlaceTrackedOrder(
                SeedCustomerId,
                storeId,
                new List<CartItemRequest> { new(productId, 8) },
                couponCode: null);

            Assert.That(order.Status, Is.EqualTo("Placed"));
            Assert.That(order.SubTotal, Is.EqualTo(600.00m));
            Assert.That(GetBatchQuantity(batchId), Is.EqualTo(0));
        }

        [Test]
        public void TC03_BR3_OrderExceedingStockThrowsInsufficientStockException()
        {
            int storeId = CreateTestStore();
            int product1Id = CreateTestProduct(unitPrice: 100.00m, reorderLevel: 5);
            int product2Id = CreateTestProduct(unitPrice: 50.00m, reorderLevel: 5);

            int batch1Id = CreateTestValidBatch(storeId, product1Id, quantity: 10, unitCost: 60.00m, daysUntilExpiry: 10);
            int batch2Id = CreateTestValidBatch(storeId, product2Id, quantity: 4, unitCost: 30.00m, daysUntilExpiry: 10);

            int orderCountBefore = Service.GetAllOrders().Count;

            Assert.Throws<InsufficientStockException>(() =>
                Service.PlaceOrder(
                    SeedCustomerId,
                    storeId,
                    new List<CartItemRequest> { new(product1Id, 3), new(product2Id, 5) },
                    null));

            // Transaction rollback must leave both batches untouched and create no order.
            Assert.That(GetBatchQuantity(batch1Id), Is.EqualTo(10));
            Assert.That(GetBatchQuantity(batch2Id), Is.EqualTo(4));
            Assert.That(Service.GetAllOrders().Count, Is.EqualTo(orderCountBefore));
        }

        [Test]
        public void TC04_BR4_ValidCouponAppliesDiscount()
        {
            int storeId = CreateTestStore();
            int productId = CreateTestProduct(unitPrice: 175.00m, reorderLevel: 5);
            CreateTestValidBatch(storeId, productId, quantity: 10, unitCost: 100.00m, daysUntilExpiry: 15);

            // Cart SubTotal = 2 * 175.00 = 350.00 (>= QUICK50 MinCartValue 300.00).
            Order order = PlaceTrackedOrder(
                SeedCustomerId,
                storeId,
                new List<CartItemRequest> { new(productId, 2) },
                couponCode: "QUICK50");

            Assert.That(order.CouponId, Is.Not.Null);
            Assert.That(order.SubTotal, Is.EqualTo(350.00m));
            Assert.That(order.DiscountAmount, Is.EqualTo(50.00m));
            Assert.That(order.DeliveryFee, Is.EqualTo(25.00m));
            Assert.That(order.GrandTotal, Is.EqualTo(325.00m));
        }

        [Test]
        public void TC04_BR4_ExpiredOrBelowMinCartCouponThrowsInvalidCouponException()
        {
            int storeId = CreateTestStore();
            int productId = CreateTestProduct(unitPrice: 100.00m, reorderLevel: 5);
            int batchId = CreateTestValidBatch(storeId, productId, quantity: 10, unitCost: 60.00m, daysUntilExpiry: 15);

            // Expired coupon (EXPIRED25).
            Assert.Throws<InvalidCouponException>(() =>
                Service.PlaceOrder(
                    SeedCustomerId,
                    storeId,
                    new List<CartItemRequest> { new(productId, 2) },
                    "EXPIRED25"));

            // Inactive coupon (INACTIVE40).
            Assert.Throws<InvalidCouponException>(() =>
                Service.PlaceOrder(
                    SeedCustomerId,
                    storeId,
                    new List<CartItemRequest> { new(productId, 3) },
                    "INACTIVE40"));

            // Below minimum cart value (SubTotal 200.00 < QUICK50 MinCartValue 300.00).
            Assert.Throws<InvalidCouponException>(() =>
                Service.PlaceOrder(
                    SeedCustomerId,
                    storeId,
                    new List<CartItemRequest> { new(productId, 2) },
                    "QUICK50"));

            Assert.That(GetBatchQuantity(batchId), Is.EqualTo(10));
        }

        [Test]
        public void TC01_BR2_ExpiryDateBoundaryTodayRejectedAndTomorrowAccepted()
        {
            int storeId = CreateTestStore();
            int productId = CreateTestProduct(unitPrice: 60.00m, reorderLevel: 5);

            // Boundary: ExpiryDate == Today must be rejected when adding stock.
            StockBatch expiringToday = new(
                0,
                storeId,
                productId,
                10,
                40.00m,
                DateTime.Today,
                DateTime.Today.AddDays(-5));

            Assert.Throws<ExpiredBatchException>(() => Service.AddStockBatch(expiringToday));

            // Boundary: ExpiryDate == Today already in DB must be treated as expired during PlaceOrder.
            int todayBatchId = InsertBatchDirectly(
                storeId,
                productId,
                quantity: 10,
                unitCost: 40.00m,
                expiryDate: DateTime.Today,
                receivedDate: DateTime.Today.AddDays(-5));

            Assert.Throws<ExpiredBatchException>(() =>
                Service.PlaceOrder(SeedCustomerId, storeId, new List<CartItemRequest> { new(productId, 1) }, null));
            Assert.That(GetBatchQuantity(todayBatchId), Is.EqualTo(10));

            // Boundary: ExpiryDate == Today + 1 day must succeed and be allocated first.
            int tomorrowBatchId = CreateTestValidBatch(storeId, productId, quantity: 5, unitCost: 42.00m, daysUntilExpiry: 1);
            Order order = PlaceTrackedOrder(
                SeedCustomerId,
                storeId,
                new List<CartItemRequest> { new(productId, 2) },
                couponCode: null);

            Assert.That(order.Status, Is.EqualTo("Placed"));
            Assert.That(GetBatchQuantity(tomorrowBatchId), Is.EqualTo(3));
            Assert.That(GetBatchQuantity(todayBatchId), Is.EqualTo(10));
        }

        [Test]
        public void TC03_BR3_StockBoundaryExactZeroNegativeAndOverOne()
        {
            int storeId = CreateTestStore();
            int productId = CreateTestProduct(unitPrice: 50.00m, reorderLevel: 5);
            int batchId = CreateTestValidBatch(storeId, productId, quantity: 6, unitCost: 30.00m, daysUntilExpiry: 5);

            // Boundary: 0 and -1 quantities rejected by validation.
            Assert.Throws<QuickCommerceException>(() =>
                Service.PlaceOrder(SeedCustomerId, storeId, new List<CartItemRequest> { new(productId, 0) }, null));
            Assert.Throws<QuickCommerceException>(() =>
                Service.PlaceOrder(SeedCustomerId, storeId, new List<CartItemRequest> { new(productId, -1) }, null));

            // Boundary: available + 1 (7 > 6) throws InsufficientStockException and leaves stock unchanged.
            Assert.Throws<InsufficientStockException>(() =>
                Service.PlaceOrder(SeedCustomerId, storeId, new List<CartItemRequest> { new(productId, 7) }, null));
            Assert.That(GetBatchQuantity(batchId), Is.EqualTo(6));

            // Boundary: exactly available stock (6 == 6) succeeds and leaves 0.
            Order order = PlaceTrackedOrder(
                SeedCustomerId,
                storeId,
                new List<CartItemRequest> { new(productId, 6) },
                couponCode: null);

            Assert.That(order.Status, Is.EqualTo("Placed"));
            Assert.That(GetBatchQuantity(batchId), Is.EqualTo(0));
        }

        [Test]
        public void TC04_BR4_CouponBoundaryMinCartAndValidityDates()
        {
            int storeId = CreateTestStore();
            int lowProductId = CreateTestProduct(unitPrice: 299.99m, reorderLevel: 5);
            int exactProductId = CreateTestProduct(unitPrice: 300.00m, reorderLevel: 5);

            CreateTestValidBatch(storeId, lowProductId, quantity: 5, unitCost: 150.00m, daysUntilExpiry: 10);
            CreateTestValidBatch(storeId, exactProductId, quantity: 5, unitCost: 150.00m, daysUntilExpiry: 10);

            string todayOnlyCoupon = CreateTestCoupon(
                discountAmount: 50.00m,
                minCartValue: 300.00m,
                validFrom: DateTime.Today,
                validTo: DateTime.Today);

            string futureCoupon = CreateTestCoupon(
                discountAmount: 50.00m,
                minCartValue: 100.00m,
                validFrom: DateTime.Today.AddDays(1),
                validTo: DateTime.Today.AddDays(10));

            string endedYesterdayCoupon = CreateTestCoupon(
                discountAmount: 50.00m,
                minCartValue: 100.00m,
                validFrom: DateTime.Today.AddDays(-10),
                validTo: DateTime.Today.AddDays(-1));

            string cappedCoupon = CreateTestCoupon(
                discountAmount: 500.00m,
                minCartValue: 300.00m,
                validFrom: DateTime.Today,
                validTo: DateTime.Today.AddDays(5));

            // Boundary: MinCartValue - 0.01m (299.99 < 300.00) must fail.
            Assert.Throws<InvalidCouponException>(() =>
                Service.PlaceOrder(SeedCustomerId, storeId, new List<CartItemRequest> { new(lowProductId, 1) }, todayOnlyCoupon));

            // Boundary: future ValidFrom and past ValidTo must fail.
            Assert.Throws<InvalidCouponException>(() =>
                Service.PlaceOrder(SeedCustomerId, storeId, new List<CartItemRequest> { new(exactProductId, 1) }, futureCoupon));
            Assert.Throws<InvalidCouponException>(() =>
                Service.PlaceOrder(SeedCustomerId, storeId, new List<CartItemRequest> { new(exactProductId, 1) }, endedYesterdayCoupon));

            // Negative: non-existent coupon code must fail.
            Assert.Throws<InvalidCouponException>(() =>
                Service.PlaceOrder(SeedCustomerId, storeId, new List<CartItemRequest> { new(exactProductId, 1) }, "NO_SUCH_CODE"));

            // Boundary: SubTotal == MinCartValue (300.00) on ValidFrom == ValidTo == Today must succeed.
            Order exactOrder = PlaceTrackedOrder(
                SeedCustomerId,
                storeId,
                new List<CartItemRequest> { new(exactProductId, 1) },
                todayOnlyCoupon);

            Assert.That(exactOrder.SubTotal, Is.EqualTo(300.00m));
            Assert.That(exactOrder.DiscountAmount, Is.EqualTo(50.00m));
            Assert.That(exactOrder.DeliveryFee, Is.EqualTo(25.00m));
            Assert.That(exactOrder.GrandTotal, Is.EqualTo(275.00m));

            // Boundary: coupon discount exceeding SubTotal is capped at SubTotal.
            Order cappedOrder = PlaceTrackedOrder(
                SeedCustomerId,
                storeId,
                new List<CartItemRequest> { new(exactProductId, 1) },
                cappedCoupon);

            Assert.That(cappedOrder.DiscountAmount, Is.EqualTo(300.00m));
            Assert.That(cappedOrder.GrandTotal, Is.EqualTo(25.00m));
        }
    }
}
