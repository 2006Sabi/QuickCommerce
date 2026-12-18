using Microsoft.Data.SqlClient;
using NUnit.Framework;
using QuickCommerceApp.Dao;
using QuickCommerceApp.Entity;
using QuickCommerceApp.Exceptions;
using QuickCommerceApp.Tests.Helpers;
using QuickCommerceApp.Util;

namespace QuickCommerceApp.Tests
{
    [TestFixture]
    public class CrudAndEntityCoverageTests : TestDataHelper
    {
        [Test]
        public void FR1_Crud_ReadAndInsertCatalogEntitiesPositiveAndNegative()
        {
            // Positive reads across all reference/catalog views.
            List<DarkStore> stores = Service.GetAllDarkStores();
            List<Product> products = Service.GetAllProducts();
            List<StockBatch> batches = Service.GetAllStockBatches();
            List<StockBatchView> batchViews = Service.GetStockBatchViews();
            List<Customer> customers = Service.GetAllCustomers();
            List<Coupon> coupons = Service.GetAllCoupons();
            List<Rider> riders = Service.GetAllRiders();
            List<Order> orders = Service.GetAllOrders();

            Assert.That(stores, Is.Not.Empty);
            Assert.That(products, Is.Not.Empty);
            Assert.That(batches, Is.Not.Empty);
            Assert.That(batchViews, Is.Not.Empty);
            Assert.That(customers, Is.Not.Empty);
            Assert.That(coupons, Is.Not.Empty);
            Assert.That(riders, Is.Not.Empty);
            Assert.That(orders, Is.Not.Empty);

            // Verify mapped property values on read models.
            Assert.That(stores[0].StoreName, Is.Not.Empty);
            Assert.That(stores[0].City, Is.Not.Empty);
            Assert.That(stores[0].Address, Is.Not.Empty);
            Assert.That(products[0].ProductName, Is.Not.Empty);
            Assert.That(products[0].Category, Is.Not.Empty);
            Assert.That(customers[0].FullName, Is.Not.Empty);
            Assert.That(customers[0].Phone, Is.Not.Empty);
            Assert.That(customers[0].Email, Is.Not.Empty);
            Assert.That(customers[0].DeliveryAddress, Is.Not.Empty);
            Assert.That(coupons[0].CouponId, Is.GreaterThan(0));
            Assert.That(coupons[0].CouponCode, Is.Not.Empty);
            Assert.That(coupons[0].ValidFrom, Is.LessThanOrEqualTo(coupons[0].ValidTo));
            Assert.That(riders[0].FullName, Is.Not.Empty);
            Assert.That(riders[0].Phone, Is.Not.Empty);
            Assert.That(riders[0].VehicleNumber, Is.Not.Empty);
            Assert.That(orders[0].OrderDate, Is.GreaterThan(DateTime.MinValue));

            // Negative & duplicate checks on AddDarkStore.
            Assert.Throws<QuickCommerceException>(() => Service.AddDarkStore(null!));
            Assert.Throws<QuickCommerceException>(() => Service.AddDarkStore(new DarkStore(0, "Name", "", "Address", true)));
            Assert.Throws<QuickCommerceException>(() => Service.AddDarkStore(new DarkStore(0, "Name", "City", "", true)));

            int storeId = CreateTestStore();
            DarkStore createdStore = Service.GetAllDarkStores().First(s => s.StoreId == storeId);
            Assert.Throws<SqlException>(() =>
                Service.AddDarkStore(new DarkStore(0, createdStore.StoreName, createdStore.City, "Another Addr", true)));

            // Negative & duplicate checks on AddProduct.
            Assert.Throws<QuickCommerceException>(() => Service.AddProduct(null!));
            Assert.Throws<QuickCommerceException>(() => Service.AddProduct(new Product(0, "Name", "", 10.00m, 5)));
            Assert.Throws<QuickCommerceException>(() => Service.AddProduct(new Product(0, "Name", "Dairy", 10.00m, -1)));

            int productId = CreateTestProduct(unitPrice: 40.00m, reorderLevel: 5);
            Product createdProduct = Service.GetAllProducts().First(p => p.ProductId == productId);
            Assert.Throws<SqlException>(() =>
                Service.AddProduct(new Product(0, createdProduct.ProductName, "Dairy", 45.00m, 5)));

            // Negative checks on AddStockBatch.
            Assert.Throws<QuickCommerceException>(() => Service.AddStockBatch(null!));
            Assert.Throws<QuickCommerceException>(() =>
                Service.AddStockBatch(new StockBatch(0, storeId, productId, 5, -1.00m, DateTime.Today.AddDays(5), DateTime.Today)));
            Assert.Throws<EntityNotFoundException>(() =>
                Service.AddStockBatch(new StockBatch(0, 999999, productId, 5, 10.00m, DateTime.Today.AddDays(5), DateTime.Today)));
            Assert.Throws<EntityNotFoundException>(() =>
                Service.AddStockBatch(new StockBatch(0, storeId, 999999, 5, 10.00m, DateTime.Today.AddDays(5), DateTime.Today)));

            // Inactive dark store rejects order placement.
            int inactiveStoreId = CreateTestStore(isActive: false);
            CreateTestValidBatch(inactiveStoreId, productId, quantity: 5, unitCost: 20.00m, daysUntilExpiry: 5);
            Assert.Throws<QuickCommerceException>(() =>
                Service.PlaceOrder(SeedCustomerId, inactiveStoreId, new List<CartItemRequest> { new(productId, 1) }, null));

            // Duplicate product lines in a single cart consolidate properly.
            CreateTestValidBatch(storeId, productId, quantity: 6, unitCost: 20.00m, daysUntilExpiry: 5);
            Order consolidatedOrder = PlaceTrackedOrder(
                SeedCustomerId,
                storeId,
                new List<CartItemRequest> { new(productId, 2), new(productId, 3) },
                couponCode: null);
            Assert.That(consolidatedOrder.SubTotal, Is.EqualTo(200.00m));
            List<OrderItem> consolidatedItems = Service.GetOrderItemsByOrderId(consolidatedOrder.OrderId);
            Assert.That(consolidatedItems.Sum(i => i.Quantity), Is.EqualTo(5));
        }

        [Test]
        public void EntitiesAndExceptions_ConstructorsPropertiesAndConfigCovered()
        {
            DarkStore store = new()
            {
                StoreId = 1,
                StoreName = "Hub",
                City = "Bengaluru",
                Address = "1st Main",
                IsActive = true
            };
            Assert.That(store.StoreId, Is.EqualTo(1));
            Assert.That(store.StoreName, Is.EqualTo("Hub"));
            Assert.That(store.City, Is.EqualTo("Bengaluru"));
            Assert.That(store.Address, Is.EqualTo("1st Main"));
            Assert.That(store.IsActive, Is.True);

            Product product = new()
            {
                ProductId = 2,
                ProductName = "Milk",
                Category = "Dairy",
                UnitPrice = 68.00m,
                ReorderLevel = 10
            };
            Assert.That(product.ProductId, Is.EqualTo(2));
            Assert.That(product.ProductName, Is.EqualTo("Milk"));
            Assert.That(product.Category, Is.EqualTo("Dairy"));
            Assert.That(product.UnitPrice, Is.EqualTo(68.00m));
            Assert.That(product.ReorderLevel, Is.EqualTo(10));

            DateTime expiry = DateTime.Today.AddDays(5);
            DateTime received = DateTime.Today;
            StockBatch batch = new()
            {
                BatchId = 3,
                StoreId = 1,
                ProductId = 2,
                QuantityAvailable = 15,
                UnitCost = 45.00m,
                ExpiryDate = expiry,
                ReceivedDate = received
            };
            Assert.That(batch.BatchId, Is.EqualTo(3));
            Assert.That(batch.StoreId, Is.EqualTo(1));
            Assert.That(batch.ProductId, Is.EqualTo(2));
            Assert.That(batch.QuantityAvailable, Is.EqualTo(15));
            Assert.That(batch.UnitCost, Is.EqualTo(45.00m));
            Assert.That(batch.ExpiryDate, Is.EqualTo(expiry));
            Assert.That(batch.ReceivedDate, Is.EqualTo(received));

            Customer customer = new()
            {
                CustomerId = 4,
                FullName = "Aarav",
                Phone = "9999999999",
                Email = "a@b.com",
                DeliveryAddress = "Street 1"
            };
            Assert.That(customer.CustomerId, Is.EqualTo(4));
            Assert.That(customer.FullName, Is.EqualTo("Aarav"));
            Assert.That(customer.Phone, Is.EqualTo("9999999999"));
            Assert.That(customer.Email, Is.EqualTo("a@b.com"));
            Assert.That(customer.DeliveryAddress, Is.EqualTo("Street 1"));

            Coupon coupon = new()
            {
                CouponId = 5,
                CouponCode = "SAVE50",
                DiscountAmount = 50.00m,
                MinCartValue = 200.00m,
                ValidFrom = received,
                ValidTo = expiry,
                IsActive = true
            };
            Assert.That(coupon.CouponId, Is.EqualTo(5));
            Assert.That(coupon.CouponCode, Is.EqualTo("SAVE50"));
            Assert.That(coupon.DiscountAmount, Is.EqualTo(50.00m));
            Assert.That(coupon.MinCartValue, Is.EqualTo(200.00m));
            Assert.That(coupon.ValidFrom, Is.EqualTo(received));
            Assert.That(coupon.ValidTo, Is.EqualTo(expiry));
            Assert.That(coupon.IsActive, Is.True);

            Rider rider = new()
            {
                RiderId = 6,
                FullName = "Vikram",
                Phone = "8888888888",
                VehicleNumber = "KA-01-EV-1000",
                IsAvailable = true
            };
            Assert.That(rider.RiderId, Is.EqualTo(6));
            Assert.That(rider.FullName, Is.EqualTo("Vikram"));
            Assert.That(rider.Phone, Is.EqualTo("8888888888"));
            Assert.That(rider.VehicleNumber, Is.EqualTo("KA-01-EV-1000"));
            Assert.That(rider.IsAvailable, Is.True);

            Order order = new()
            {
                OrderId = 7,
                CustomerId = 4,
                StoreId = 1,
                RiderId = 6,
                CouponId = 5,
                OrderDate = received,
                Status = "Placed",
                SubTotal = 200.00m,
                DiscountAmount = 50.00m,
                DeliveryFee = 25.00m,
                GrandTotal = 175.00m
            };
            Assert.That(order.OrderId, Is.EqualTo(7));
            Assert.That(order.CustomerId, Is.EqualTo(4));
            Assert.That(order.StoreId, Is.EqualTo(1));
            Assert.That(order.RiderId, Is.EqualTo(6));
            Assert.That(order.CouponId, Is.EqualTo(5));
            Assert.That(order.OrderDate, Is.EqualTo(received));
            Assert.That(order.Status, Is.EqualTo("Placed"));
            Assert.That(order.SubTotal, Is.EqualTo(200.00m));
            Assert.That(order.DiscountAmount, Is.EqualTo(50.00m));
            Assert.That(order.DeliveryFee, Is.EqualTo(25.00m));
            Assert.That(order.GrandTotal, Is.EqualTo(175.00m));

            OrderItem item = new()
            {
                OrderItemId = 8,
                OrderId = 7,
                ProductId = 2,
                BatchId = 3,
                Quantity = 2,
                UnitPrice = 68.00m,
                LineTotal = 136.00m
            };
            Assert.That(item.OrderItemId, Is.EqualTo(8));
            Assert.That(item.OrderId, Is.EqualTo(7));
            Assert.That(item.ProductId, Is.EqualTo(2));
            Assert.That(item.BatchId, Is.EqualTo(3));
            Assert.That(item.Quantity, Is.EqualTo(2));
            Assert.That(item.UnitPrice, Is.EqualTo(68.00m));
            Assert.That(item.LineTotal, Is.EqualTo(136.00m));

            // Exercise default & inner-exception constructors across all exception classes.
            Exception inner = new InvalidOperationException("inner");
            Assert.That(new QuickCommerceException().Message, Is.Not.Empty);
            Assert.That(new QuickCommerceException("m", inner).InnerException, Is.SameAs(inner));
            Assert.That(new EntityNotFoundException().Message, Is.Not.Empty);
            Assert.That(new EntityNotFoundException("m", inner).InnerException, Is.SameAs(inner));
            Assert.That(new ExpiredBatchException().Message, Is.Not.Empty);
            Assert.That(new ExpiredBatchException("m", inner).InnerException, Is.SameAs(inner));
            Assert.That(new InsufficientStockException().Message, Is.Not.Empty);
            Assert.That(new InsufficientStockException("m", inner).InnerException, Is.SameAs(inner));
            Assert.That(new InvalidCouponException().Message, Is.Not.Empty);
            Assert.That(new InvalidCouponException("m", inner).InnerException, Is.SameAs(inner));
            Assert.That(new InvalidOrderStateException().Message, Is.Not.Empty);
            Assert.That(new InvalidOrderStateException("m", inner).InnerException, Is.SameAs(inner));

            // Verify configuration helper outputs.
            Assert.That(DbPropertyReader.GetConnectionString(), Does.Contain("Quickecommerce"));
            Assert.That(DbPropertyReader.GetCommandTimeoutSeconds(), Is.GreaterThan(0));

            // Verify report/view record properties.
            StockBatchView batchView = Service.GetStockBatchViews()[0];
            Assert.That(batchView.BatchId, Is.GreaterThan(0));
            Assert.That(batchView.StoreId, Is.GreaterThan(0));
            Assert.That(batchView.StoreName, Is.Not.Empty);
            Assert.That(batchView.ProductId, Is.GreaterThan(0));
            Assert.That(batchView.ProductName, Is.Not.Empty);
            Assert.That(batchView.QuantityAvailable, Is.GreaterThanOrEqualTo(0));
            Assert.That(batchView.UnitCost, Is.GreaterThanOrEqualTo(0m));
            Assert.That(batchView.ExpiryDate, Is.GreaterThan(DateTime.MinValue));
            Assert.That(batchView.ReceivedDate, Is.GreaterThan(DateTime.MinValue));
            _ = batchView.IsExpired;

            LowStockReportItem lowItem = Service.GetLowStockReport()[0];
            Assert.That(lowItem.StoreName, Is.Not.Empty);
            Assert.That(lowItem.City, Is.Not.Empty);
            Assert.That(lowItem.ProductName, Is.Not.Empty);
            Assert.That(lowItem.Category, Is.Not.Empty);

            ExpiredStockReportItem expiredItem = Service.GetExpiredStockReport()[0];
            Assert.That(expiredItem.StoreId, Is.GreaterThan(0));
            Assert.That(expiredItem.StoreName, Is.Not.Empty);
            Assert.That(expiredItem.City, Is.Not.Empty);
            Assert.That(expiredItem.ProductId, Is.GreaterThan(0));
            Assert.That(expiredItem.ProductName, Is.Not.Empty);

            BestSellingProductReportItem bestItem = Service.GetBestSellingProductsReport()[0];
            Assert.That(bestItem.StoreId, Is.GreaterThan(0));
            Assert.That(bestItem.StoreName, Is.Not.Empty);
            Assert.That(bestItem.City, Is.Not.Empty);
            Assert.That(bestItem.ProductId, Is.GreaterThan(0));
            Assert.That(bestItem.ProductName, Is.Not.Empty);
            Assert.That(bestItem.Category, Is.Not.Empty);

            RestockSuggestion restock = Service.GetRestockSuggestions()[0];
            Assert.That(restock.StoreName, Is.Not.Empty);
            Assert.That(restock.ProductName, Is.Not.Empty);
        }
    }
}
