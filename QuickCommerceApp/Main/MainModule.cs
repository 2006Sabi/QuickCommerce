using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Microsoft.Data.SqlClient;
using QuickCommerceApp.Dao;
using QuickCommerceApp.Entity;
using QuickCommerceApp.Exceptions;
using QuickCommerceApp.Util;

namespace QuickCommerceApp.Main
{
    [ExcludeFromCodeCoverage]
    public class MainModule
    {
        private static readonly IDarkStoreService Service = new DarkStoreServiceImpl();
        private static readonly string[] DateInputFormats = { "yyyy-MM-dd", "yyyy/MM/dd" };

        public static void Main(string[] args)
        {
            PrintStartupBanner();

            bool running = true;
            while (running)
            {
                PrintMainMenu();
                string? choice = Console.ReadLine();
                if (choice is null)
                {
                    break;
                }

                choice = choice.Trim();
                bool shouldPause = true;

                try
                {
                    switch (choice)
                    {
                        case "1":
                            HandleViewInventoryCatalog();
                            break;
                        case "2":
                            HandleAddDarkStore();
                            break;
                        case "3":
                            HandleAddProduct();
                            break;
                        case "4":
                            HandleAddStockBatch();
                            break;
                        case "5":
                            HandlePlaceOrder();
                            break;
                        case "6":
                            HandleUpdateOrderStatus();
                            break;
                        case "7":
                            HandleCancelOrder();
                            break;
                        case "8":
                            HandleViewRestockSuggestions();
                            break;
                        case "9":
                            HandleReportsMenu();
                            shouldPause = false;
                            break;
                        case "0":
                            running = false;
                            shouldPause = false;
                            Console.WriteLine("\nExiting Quick-Commerce system. Goodbye!");
                            break;
                        case "10":
                            HandleViewReferenceData();
                            break;
                        default:
                            Console.WriteLine("\n[Input Error] Invalid option. Please enter a number from 0 to 10.");
                            break;
                    }
                }
                catch (QuickCommerceException ex)
                {
                    Console.WriteLine($"\n[Business Rule Error] {ex.Message}");
                }
                catch (SqlException ex)
                {
                    PrintSqlError(ex);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"\n[System Error] {ex.Message}");
                }

                if (running && shouldPause)
                {
                    PauseForUser();
                }
            }
        }

        private static void PrintStartupBanner()
        {
            Console.WriteLine("===================================================================================");
            Console.WriteLine("            QUICK-COMMERCE DARK STORE INVENTORY & FULFILMENT SYSTEM");
            Console.WriteLine("===================================================================================");

            string serverName = "(unknown)";
            string databaseName = "(unknown)";

            try
            {
                string connStr = DbPropertyReader.GetConnectionString();
                SqlConnectionStringBuilder builder = new(connStr);
                if (!string.IsNullOrWhiteSpace(builder.DataSource))
                {
                    serverName = builder.DataSource;
                }

                if (!string.IsNullOrWhiteSpace(builder.InitialCatalog))
                {
                    databaseName = builder.InitialCatalog;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Config Warning] Could not read connection details: {ex.Message}");
            }

            Console.WriteLine($"  Server   : {serverName}");
            Console.WriteLine($"  Database : {databaseName}");
            Console.WriteLine("-----------------------------------------------------------------------------------");

            try
            {
                List<DarkStore> stores = Service.GetAllDarkStores();
                List<Product> products = Service.GetAllProducts();
                List<StockBatchView> batches = Service.GetStockBatchViews();
                List<Customer> customers = Service.GetAllCustomers();
                List<Coupon> coupons = Service.GetAllCoupons();
                List<Rider> riders = Service.GetAllRiders();
                List<Order> orders = Service.GetAllOrders();

                int activeStores = stores.Count(s => s.IsActive);
                int validBatches = batches.Count(b => !b.IsExpired);
                int expiredBatches = batches.Count(b => b.IsExpired);
                int activeCoupons = coupons.Count(IsCouponUsableToday);
                int availableRiders = riders.Count(r => r.IsAvailable);

                int placedCount = orders.Count(o => o.Status == "Placed");
                int packedCount = orders.Count(o => o.Status == "Packed");
                int outForDeliveryCount = orders.Count(o => o.Status == "OutForDelivery");
                int openOrders = placedCount + packedCount + outForDeliveryCount;

                Console.WriteLine("  LIVE DATABASE SUMMARY");
                Console.WriteLine($"  - Dark Stores      : {stores.Count,-5} ({activeStores} active)");
                Console.WriteLine($"  - Products         : {products.Count,-5}");
                Console.WriteLine($"  - Stock Batches    : {batches.Count,-5} ({validBatches} valid, {expiredBatches} expired)");
                Console.WriteLine($"  - Customers        : {customers.Count,-5}");
                Console.WriteLine($"  - Active Coupons   : {activeCoupons,-5} (of {coupons.Count} total)");
                Console.WriteLine($"  - Available Riders : {availableRiders,-5} (of {riders.Count} total)");
                Console.WriteLine($"  - Open Orders      : {openOrders,-5} (Placed: {placedCount}, Packed: {packedCount}, OutForDelivery: {outForDeliveryCount})");
            }
            catch (SqlException ex)
            {
                Console.WriteLine($"  [Connection Warning] Could not query live database summary: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  [Startup Warning] Could not load live database summary: {ex.Message}");
            }

            Console.WriteLine("-----------------------------------------------------------------------------------");
            Console.WriteLine("  Tip: Enter 1 or 10 anytime to inspect available IDs before creating orders or batches.");
            Console.WriteLine("===================================================================================");
        }

        private static void PrintMainMenu()
        {
            Console.WriteLine();
            Console.WriteLine("==================================== MAIN MENU ====================================");
            Console.WriteLine("  Inventory & Catalog (FR1)");
            Console.WriteLine("    1. View Dark Stores, Products & Stock Batches");
            Console.WriteLine("    2. Add New Dark Store");
            Console.WriteLine("    3. Add New Product");
            Console.WriteLine("    4. Add Incoming Stock Batch");
            Console.WriteLine("  Orders & Fulfilment (FR2-FR4)");
            Console.WriteLine("    5. Place Order (FEFO + Coupon)");
            Console.WriteLine("    6. Update Order Status & Rider");
            Console.WriteLine("    7. Cancel Order & Restore Stock");
            Console.WriteLine("  Analytics & Reference (FR5, R1-R3)");
            Console.WriteLine("    8. Restock Suggestions (30-Day Sales Avg)");
            Console.WriteLine("    9. Reports (R1 Low Stock / R2 Expired Stock / R3 Best Sellers)");
            Console.WriteLine("   10. View Customers, Coupons, Riders & Orders");
            Console.WriteLine("    0. Exit");
            Console.WriteLine("-----------------------------------------------------------------------------------");
            Console.Write("Select an option (0-10): ");
        }

        private static void HandleViewInventoryCatalog()
        {
            PrintSectionHeader("INVENTORY & CATALOG OVERVIEW (FR1)");
            DisplayDarkStores();
            DisplayProducts();
            DisplayStockBatches();
        }

        private static void HandleAddDarkStore()
        {
            PrintSectionHeader("ADD NEW DARK STORE (FR1)");
            DisplayDarkStores();
            Console.WriteLine("Tip: Store Name + City must be unique. Press Enter on the first prompt or type 'cancel' anytime to go back.");

            string? storeName = ReadRequiredString("Enter Store Name (or press Enter to cancel): ", allowEmptyToCancel: true);
            if (storeName is null)
            {
                PrintCancelled();
                return;
            }

            string? city = ReadRequiredString("Enter City: ");
            if (city is null)
            {
                PrintCancelled();
                return;
            }

            string? address = ReadRequiredString("Enter Address: ");
            if (address is null)
            {
                PrintCancelled();
                return;
            }

            bool? isActive = ReadYesNo("Is Store Active? (y/n): ");
            if (!isActive.HasValue)
            {
                PrintCancelled();
                return;
            }

            DarkStore store = new(0, storeName, city, address, isActive.Value);
            int newId = Service.AddDarkStore(store);
            Console.WriteLine($"\n[Success] Dark Store created with StoreId = {newId} ({storeName}, {city}).");
        }

        private static void HandleAddProduct()
        {
            PrintSectionHeader("ADD NEW PRODUCT (FR1)");
            DisplayProducts();
            Console.WriteLine("Tip: Product Name must be unique. Press Enter on the first prompt or type 'cancel' anytime to go back.");

            string? productName = ReadRequiredString("Enter Product Name (or press Enter to cancel): ", allowEmptyToCancel: true);
            if (productName is null)
            {
                PrintCancelled();
                return;
            }

            string? category = ReadRequiredString("Enter Category (e.g., Dairy, Bakery, Beverages): ");
            if (category is null)
            {
                PrintCancelled();
                return;
            }

            decimal? unitPrice = ReadNonNegativeDecimal("Enter Unit Price (Rs.): ");
            if (!unitPrice.HasValue)
            {
                PrintCancelled();
                return;
            }

            int? reorderLevel = ReadNonNegativeInt("Enter Reorder Level (minimum stock threshold): ");
            if (!reorderLevel.HasValue)
            {
                PrintCancelled();
                return;
            }

            Product product = new(0, productName, category, unitPrice.Value, reorderLevel.Value);
            int newId = Service.AddProduct(product);
            Console.WriteLine($"\n[Success] Product created with ProductId = {newId} ({productName}, {FormatCurrency(unitPrice.Value)}).");
        }

        private static void HandleAddStockBatch()
        {
            PrintSectionHeader("ADD INCOMING STOCK BATCH (FR1)");

            List<DarkStore> stores = Service.GetAllDarkStores();
            List<Product> products = Service.GetAllProducts();
            DisplayDarkStores(stores);
            DisplayProducts(products);

            Console.WriteLine("Tip: Press Enter on StoreId/ProductId or type 'cancel' anytime to return to the menu.");
            int? storeId = ReadPositiveInt("Enter StoreId (or press Enter to cancel): ", allowEmptyToCancel: true);
            if (!storeId.HasValue)
            {
                PrintCancelled();
                return;
            }

            DarkStore? selectedStore = stores.FirstOrDefault(s => s.StoreId == storeId.Value);
            if (selectedStore is not null)
            {
                Console.WriteLine($"Selected Store: #{selectedStore.StoreId} - {selectedStore.StoreName} ({selectedStore.City})");
            }

            int? productId = ReadPositiveInt("Enter ProductId (or press Enter to cancel): ", allowEmptyToCancel: true);
            if (!productId.HasValue)
            {
                PrintCancelled();
                return;
            }

            Product? selectedProduct = products.FirstOrDefault(p => p.ProductId == productId.Value);
            if (selectedProduct is not null)
            {
                Console.WriteLine($"Selected Product: #{selectedProduct.ProductId} - {selectedProduct.ProductName} ({FormatCurrency(selectedProduct.UnitPrice)})");
            }

            int? quantity = ReadPositiveInt("Enter Quantity Available: ");
            if (!quantity.HasValue)
            {
                PrintCancelled();
                return;
            }

            decimal? unitCost = ReadNonNegativeDecimal("Enter Unit Cost (Rs.): ");
            if (!unitCost.HasValue)
            {
                PrintCancelled();
                return;
            }

            DateTime? expiryDate = ReadDate("Enter Expiry Date (YYYY-MM-DD, must be a future date): ");
            if (!expiryDate.HasValue)
            {
                PrintCancelled();
                return;
            }

            DateTime? receivedDate = ReadDate(
                $"Enter Received Date (YYYY-MM-DD, press Enter for today {DateTime.Today:yyyy-MM-dd}): ",
                defaultOnEmpty: DateTime.Today);
            if (!receivedDate.HasValue)
            {
                PrintCancelled();
                return;
            }

            StockBatch batch = new(0, storeId.Value, productId.Value, quantity.Value, unitCost.Value, expiryDate.Value, receivedDate.Value);
            int batchId = Service.AddStockBatch(batch);
            Console.WriteLine(
                $"\n[Success] Stock Batch added with BatchId = {batchId} " +
                $"(Store #{storeId.Value}, Product #{productId.Value}, Qty: {quantity.Value}, Expiry: {expiryDate.Value:yyyy-MM-dd}).");
        }

        private static void HandlePlaceOrder()
        {
            PrintSectionHeader("PLACE ORDER - FEFO ALLOCATION & COUPON VALIDATION (FR2)");

            List<Customer> customers = Service.GetAllCustomers();
            List<DarkStore> stores = Service.GetAllDarkStores();
            List<Product> products = Service.GetAllProducts();
            List<StockBatchView> allBatches = Service.GetStockBatchViews();
            List<Coupon> coupons = Service.GetAllCoupons();

            DisplayCustomers(customers);
            int? customerId = ReadPositiveInt("Enter CustomerId (or press Enter to cancel): ", allowEmptyToCancel: true);
            if (!customerId.HasValue)
            {
                PrintCancelled();
                return;
            }

            DisplayDarkStores(stores);
            int? storeId = ReadPositiveInt("Enter StoreId (or press Enter to cancel): ", allowEmptyToCancel: true);
            if (!storeId.HasValue)
            {
                PrintCancelled();
                return;
            }

            List<StockBatchView> storeBatches = allBatches
                .Where(b => b.StoreId == storeId.Value)
                .OrderBy(b => b.IsExpired)
                .ThenBy(b => b.ProductId)
                .ThenBy(b => b.ExpiryDate)
                .ToList();

            DisplayProducts(products);
            DisplayStockBatches(storeBatches, storeId.Value);
            Console.WriteLine("Note: FEFO automatically deducts from [VALID] batches with the earliest expiry first; [EXPIRED] batches are ignored.");

            List<CartItemRequest> cart = new();
            Dictionary<int, Product> productLookup = products.ToDictionary(p => p.ProductId);

            while (true)
            {
                string prompt = cart.Count == 0
                    ? "Enter ProductId to add to cart (or press Enter to cancel): "
                    : "Enter ProductId to add to cart (or press Enter to proceed to checkout): ";

                int? productId = ReadPositiveInt(prompt, allowEmptyToCancel: true);
                if (!productId.HasValue)
                {
                    if (cart.Count == 0)
                    {
                        PrintCancelled();
                        return;
                    }
                    break;
                }

                if (productLookup.TryGetValue(productId.Value, out Product? matchedProduct))
                {
                    int validQtyAtStore = storeBatches
                        .Where(b => b.ProductId == productId.Value && !b.IsExpired)
                        .Sum(b => b.QuantityAvailable);
                    Console.WriteLine(
                        $"Selected: {matchedProduct.ProductName} | Unit Price: {FormatCurrency(matchedProduct.UnitPrice)} | " +
                        $"Valid Stock at Store #{storeId.Value}: {validQtyAtStore}");
                }

                int? qty = ReadPositiveInt("Enter Quantity: ");
                if (!qty.HasValue)
                {
                    PrintCancelled();
                    return;
                }

                cart.Add(new CartItemRequest(productId.Value, qty.Value));
                PrintCartSummary(cart, productLookup);

                bool? addMore = ReadYesNo("Add another item to cart? (y/n): ");
                if (!addMore.HasValue)
                {
                    PrintCancelled();
                    return;
                }

                if (!addMore.Value)
                {
                    break;
                }
            }

            DisplayCoupons(coupons);
            decimal estimatedSubTotal = CalculateEstimatedSubTotal(cart, productLookup);
            Console.WriteLine($"Current Cart SubTotal: {FormatCurrency(estimatedSubTotal)} (Free delivery applies at Rs. 500.00 or more; otherwise Rs. 25.00)");
            Console.Write("Enter Coupon Code (or press Enter to skip, 'cancel' to abort order): ");
            string? rawCoupon = Console.ReadLine();
            if (rawCoupon is null || IsCancelKeyword(rawCoupon))
            {
                PrintCancelled();
                return;
            }

            string? couponCode = string.IsNullOrWhiteSpace(rawCoupon) ? null : rawCoupon.Trim();

            Order order = Service.PlaceOrder(customerId.Value, storeId.Value, cart, couponCode);
            List<OrderItem> orderItems = Service.GetOrderItemsByOrderId(order.OrderId);

            Customer? customer = customers.FirstOrDefault(c => c.CustomerId == order.CustomerId);
            DarkStore? store = stores.FirstOrDefault(s => s.StoreId == order.StoreId);
            PrintOrderReceipt(order, orderItems, customer, store, couponCode, productLookup);
        }

        private static void HandleUpdateOrderStatus()
        {
            PrintSectionHeader("UPDATE ORDER STATUS & RIDER ASSIGNMENT (FR3)");

            List<Order> allOrders = Service.GetAllOrders();
            List<Customer> customers = Service.GetAllCustomers();
            List<DarkStore> stores = Service.GetAllDarkStores();
            List<Rider> riders = Service.GetAllRiders();

            List<Order> activeOrders = allOrders
                .Where(o => o.Status == "Placed" || o.Status == "Packed" || o.Status == "OutForDelivery")
                .ToList();

            if (activeOrders.Count == 0)
            {
                Console.WriteLine("No active orders (Placed / Packed / OutForDelivery) are waiting for updates.");
                return;
            }

            DisplayOrders(activeOrders, customers, stores, riders, title: "[Active / Non-Terminal Orders]");

            int? orderId = ReadPositiveInt("Enter OrderId to update (or press Enter to cancel): ", allowEmptyToCancel: true);
            if (!orderId.HasValue)
            {
                PrintCancelled();
                return;
            }

            Order? existing = allOrders.FirstOrDefault(o => o.OrderId == orderId.Value);
            if (existing is null)
            {
                // Delegate to service to surface standard EntityNotFoundException message.
                Service.UpdateOrderStatus(orderId.Value, "Packed");
                return;
            }

            if (existing.Status == "Delivered" || existing.Status == "Cancelled")
            {
                Console.WriteLine($"\nOrder #{existing.OrderId} is currently '{existing.Status}' (terminal state). No further transitions are allowed.");
                return;
            }

            string? nextStatus = PromptNextValidOrderStatus(existing, riders);
            if (nextStatus is null)
            {
                PrintCancelled();
                return;
            }

            Order updated = Service.UpdateOrderStatus(existing.OrderId, nextStatus);

            Console.WriteLine($"\n[Success] Order #{updated.OrderId} updated: '{existing.Status}' -> '{updated.Status}'.");
            if (updated.RiderId.HasValue)
            {
                Rider? assignedRider = Service.GetAllRiders().FirstOrDefault(r => r.RiderId == updated.RiderId.Value);
                string riderLabel = assignedRider is not null
                    ? $"#{assignedRider.RiderId} {assignedRider.FullName} ({assignedRider.VehicleNumber})"
                    : $"#{updated.RiderId.Value}";

                if (updated.Status == "OutForDelivery")
                {
                    Console.WriteLine($"  Assigned Rider : {riderLabel} (now marked Busy)");
                }
                else if (updated.Status == "Delivered")
                {
                    Console.WriteLine($"  Released Rider : {riderLabel} (now marked Available)");
                }
            }
        }

        private static void HandleCancelOrder()
        {
            PrintSectionHeader("CANCEL ORDER & RESTORE BATCH STOCK (FR4)");

            List<Order> allOrders = Service.GetAllOrders();
            List<Customer> customers = Service.GetAllCustomers();
            List<DarkStore> stores = Service.GetAllDarkStores();
            List<Rider> riders = Service.GetAllRiders();

            List<Order> cancellableOrders = allOrders
                .Where(o => o.Status == "Placed" || o.Status == "Packed")
                .ToList();

            if (cancellableOrders.Count == 0)
            {
                Console.WriteLine("No cancellable orders ('Placed' or 'Packed') found.");
                return;
            }

            DisplayOrders(cancellableOrders, customers, stores, riders, title: "[Cancellable Orders (Placed / Packed)]");

            int? orderId = ReadPositiveInt("Enter OrderId to cancel (or press Enter to go back): ", allowEmptyToCancel: true);
            if (!orderId.HasValue)
            {
                PrintCancelled();
                return;
            }

            Order? existing = allOrders.FirstOrDefault(o => o.OrderId == orderId.Value);
            if (existing is not null && (existing.Status == "Placed" || existing.Status == "Packed"))
            {
                bool? confirm = ReadYesNo($"Confirm cancellation of Order #{existing.OrderId} (Status: {existing.Status}, Total: {FormatCurrency(existing.GrandTotal)})? (y/n): ");
                if (!confirm.HasValue || !confirm.Value)
                {
                    PrintCancelled();
                    return;
                }
            }

            Order cancelled = Service.CancelOrder(orderId.Value);
            List<OrderItem> restoredItems = Service.GetOrderItemsByOrderId(cancelled.OrderId);
            Dictionary<int, Product> productLookup = Service.GetAllProducts().ToDictionary(p => p.ProductId);

            Console.WriteLine($"\n[Success] Order #{cancelled.OrderId} is now '{cancelled.Status}'. Batch stock has been restored:");
            foreach (OrderItem item in restoredItems)
            {
                string productName = productLookup.TryGetValue(item.ProductId, out Product? p)
                    ? p.ProductName
                    : $"Product #{item.ProductId}";
                Console.WriteLine($"  - BatchId #{item.BatchId,-4} | {Truncate(productName, 30),-30} | +{item.Quantity} units restored");
            }
        }

        private static void HandleViewRestockSuggestions()
        {
            PrintSectionHeader("RESTOCK SUGGESTIONS - 30-DAY SALES VELOCITY (FR5)");
            List<RestockSuggestion> suggestions = Service.GetRestockSuggestions();

            if (suggestions.Count == 0)
            {
                Console.WriteLine("All stocked items meet or exceed their reorder levels.");
                return;
            }

            string header =
                $"{"StoreId",-7} {"Store",-22} {"ProdId",-6} {"Product",-30} {"Valid",-6} {"Reorder",-7} {"30dSold",-7} {"Avg/Day",-8} {"SuggestQty",-10}";
            Console.WriteLine(header);
            Console.WriteLine(new string('-', header.Length));

            foreach (RestockSuggestion s in suggestions)
            {
                Console.WriteLine(
                    $"{s.StoreId,-7} {Truncate(s.StoreName, 21),-22} {s.ProductId,-6} {Truncate(s.ProductName, 29),-30} " +
                    $"{s.ValidStockQuantity,-6} {s.ReorderLevel,-7} {s.UnitsSoldLast30Days,-7} {s.AvgDailySales.ToString("F2", CultureInfo.InvariantCulture),-8} {s.SuggestedReorderQuantity,-10}");
            }

            Console.WriteLine(new string('-', header.Length));
            Console.WriteLine($"Total items needing restock: {suggestions.Count} (Formula: max(Deficit, Deficit + ceil(AvgDailySales * 7)))");
        }

        private static void HandleReportsMenu()
        {
            while (true)
            {
                Console.WriteLine();
                Console.WriteLine("================================= REPORTS MENU ====================================");
                Console.WriteLine("  1. R1: Low-Stock Products per Dark Store");
                Console.WriteLine("  2. R2: Expired Stock Value");
                Console.WriteLine("  3. R3: Best-Selling Products per Store");
                Console.WriteLine("  4. Back to Main Menu");
                Console.WriteLine("-----------------------------------------------------------------------------------");
                Console.Write("Select report option (1-4): ");

                string? choice = Console.ReadLine();
                if (choice is null)
                {
                    return;
                }

                choice = choice.Trim();
                if (choice == "4" || choice == "0" || string.IsNullOrWhiteSpace(choice))
                {
                    return;
                }

                try
                {
                    switch (choice)
                    {
                        case "1":
                            DisplayLowStockReport();
                            break;
                        case "2":
                            DisplayExpiredStockReport();
                            break;
                        case "3":
                            DisplayBestSellersReport();
                            break;
                        default:
                            Console.WriteLine("\n[Input Error] Invalid choice. Please enter 1, 2, 3, or 4.");
                            break;
                    }
                }
                catch (QuickCommerceException ex)
                {
                    Console.WriteLine($"\n[Business Rule Error] {ex.Message}");
                }
                catch (SqlException ex)
                {
                    PrintSqlError(ex);
                }

                PauseForUser();
            }
        }

        private static void HandleViewReferenceData()
        {
            PrintSectionHeader("REFERENCE DATA & ORDERS");
            List<Customer> customers = Service.GetAllCustomers();
            List<Coupon> coupons = Service.GetAllCoupons();
            List<Rider> riders = Service.GetAllRiders();
            List<Order> orders = Service.GetAllOrders();
            List<DarkStore> stores = Service.GetAllDarkStores();

            DisplayCustomers(customers);
            DisplayCoupons(coupons);
            DisplayRiders(riders);
            DisplayOrders(orders, customers, stores, riders);
        }

        private static void DisplayLowStockReport()
        {
            Console.WriteLine("\n--- R1: Low-Stock Products per Dark Store ---");
            List<LowStockReportItem> rows = Service.GetLowStockReport();
            if (rows.Count == 0)
            {
                Console.WriteLine("No low-stock items found.");
                return;
            }

            string header = $"{"Store",-22} {"City",-12} {"ProdId",-6} {"Product",-30} {"Valid",-6} {"Reorder",-7} {"Deficit",-7}";
            Console.WriteLine(header);
            Console.WriteLine(new string('-', header.Length));
            foreach (LowStockReportItem r in rows)
            {
                Console.WriteLine(
                    $"{Truncate(r.StoreName, 21),-22} {Truncate(r.City, 11),-12} {r.ProductId,-6} " +
                    $"{Truncate(r.ProductName, 29),-30} {r.ValidStockQuantity,-6} {r.ReorderLevel,-7} {r.DeficitQuantity,-7}");
            }
            Console.WriteLine(new string('-', header.Length));
            Console.WriteLine($"Total low-stock rows: {rows.Count}");
        }

        private static void DisplayExpiredStockReport()
        {
            Console.WriteLine("\n--- R2: Expired Stock Value Report ---");
            List<ExpiredStockReportItem> rows = Service.GetExpiredStockReport();
            if (rows.Count == 0)
            {
                Console.WriteLine("No expired stock found.");
                return;
            }

            decimal totalValue = 0.00m;
            int totalUnits = 0;
            string header = $"{"Store",-22} {"City",-12} {"ProdId",-6} {"Product",-30} {"ExpUnits",-9} {"ExpiredValue",-14}";
            Console.WriteLine(header);
            Console.WriteLine(new string('-', header.Length));
            foreach (ExpiredStockReportItem r in rows)
            {
                totalValue += r.ExpiredStockValue;
                totalUnits += r.ExpiredUnits;
                Console.WriteLine(
                    $"{Truncate(r.StoreName, 21),-22} {Truncate(r.City, 11),-12} {r.ProductId,-6} " +
                    $"{Truncate(r.ProductName, 29),-30} {r.ExpiredUnits,-9} {FormatCurrency(r.ExpiredStockValue),-14}");
            }
            Console.WriteLine(new string('-', header.Length));
            Console.WriteLine($"Total Expired Units: {totalUnits} | Total Expired Stock Value: {FormatCurrency(totalValue)}");
        }

        private static void DisplayBestSellersReport()
        {
            Console.WriteLine("\n--- R3: Best-Selling Products per Store ---");
            List<BestSellingProductReportItem> rows = Service.GetBestSellingProductsReport();
            if (rows.Count == 0)
            {
                Console.WriteLine("No non-cancelled order sales found.");
                return;
            }

            string header = $"{"Store",-22} {"City",-12} {"ProdId",-6} {"Product",-30} {"UnitsSold",-10} {"Revenue",-14}";
            Console.WriteLine(header);
            Console.WriteLine(new string('-', header.Length));
            foreach (BestSellingProductReportItem r in rows)
            {
                Console.WriteLine(
                    $"{Truncate(r.StoreName, 21),-22} {Truncate(r.City, 11),-12} {r.ProductId,-6} " +
                    $"{Truncate(r.ProductName, 29),-30} {r.TotalUnitsSold,-10} {FormatCurrency(r.TotalRevenue),-14}");
            }
            Console.WriteLine(new string('-', header.Length));
            Console.WriteLine($"Total rows: {rows.Count}");
        }

        private static void DisplayDarkStores(List<DarkStore>? stores = null)
        {
            stores ??= Service.GetAllDarkStores();
            Console.WriteLine($"\n[Dark Stores ({stores.Count})]");
            if (stores.Count == 0)
            {
                Console.WriteLine("No dark stores found.");
                return;
            }

            string header = $"{"ID",-4} {"Name",-24} {"City",-14} {"Status",-10} {"Address",-40}";
            Console.WriteLine(header);
            Console.WriteLine(new string('-', header.Length));
            foreach (DarkStore s in stores)
            {
                string status = s.IsActive ? "ACTIVE" : "INACTIVE";
                Console.WriteLine($"{s.StoreId,-4} {Truncate(s.StoreName, 23),-24} {Truncate(s.City, 13),-14} {status,-10} {Truncate(s.Address, 40),-40}");
            }
            Console.WriteLine(new string('-', header.Length));
        }

        private static void DisplayProducts(List<Product>? products = null)
        {
            products ??= Service.GetAllProducts();
            Console.WriteLine($"\n[Products ({products.Count})]");
            if (products.Count == 0)
            {
                Console.WriteLine("No products found.");
                return;
            }

            string header = $"{"ID",-4} {"Name",-32} {"Category",-15} {"UnitPrice",-13} {"ReorderLvl",-10}";
            Console.WriteLine(header);
            Console.WriteLine(new string('-', header.Length));
            foreach (Product p in products)
            {
                Console.WriteLine(
                    $"{p.ProductId,-4} {Truncate(p.ProductName, 31),-32} {Truncate(p.Category, 14),-15} " +
                    $"{FormatCurrency(p.UnitPrice),-13} {p.ReorderLevel,-10}");
            }
            Console.WriteLine(new string('-', header.Length));
        }

        private static void DisplayStockBatches(List<StockBatchView>? batches = null, int? filterStoreId = null)
        {
            batches ??= Service.GetStockBatchViews();
            if (filterStoreId.HasValue)
            {
                batches = batches.Where(b => b.StoreId == filterStoreId.Value).ToList();
            }

            Console.WriteLine(filterStoreId.HasValue
                ? $"\n[Stock Batches for StoreId #{filterStoreId.Value} ({batches.Count})]"
                : $"\n[Stock Batches ({batches.Count})]");

            if (batches.Count == 0)
            {
                Console.WriteLine("No stock batches found.");
                return;
            }

            string header = $"{"BatchId",-8} {"Store",-21} {"ProdId",-6} {"Product",-26} {"Qty",-5} {"UnitCost",-11} {"ExpiryDate",-12} {"Status",-10}";
            Console.WriteLine(header);
            Console.WriteLine(new string('-', header.Length));
            foreach (StockBatchView b in batches)
            {
                string status = b.IsExpired ? "[EXPIRED]" : "[VALID]";
                Console.WriteLine(
                    $"{b.BatchId,-8} {Truncate(b.StoreName, 20),-21} {b.ProductId,-6} {Truncate(b.ProductName, 25),-26} " +
                    $"{b.QuantityAvailable,-5} {FormatCurrency(b.UnitCost),-11} {b.ExpiryDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),-12} {status,-10}");
            }
            Console.WriteLine(new string('-', header.Length));
        }

        private static void DisplayCustomers(List<Customer>? customers = null)
        {
            customers ??= Service.GetAllCustomers();
            Console.WriteLine($"\n[Customers ({customers.Count})]");
            if (customers.Count == 0)
            {
                Console.WriteLine("No customers found.");
                return;
            }

            string header = $"{"ID",-4} {"Full Name",-22} {"Phone",-14} {"Email",-28} {"City / Address",-24}";
            Console.WriteLine(header);
            Console.WriteLine(new string('-', header.Length));
            foreach (Customer c in customers)
            {
                Console.WriteLine($"{c.CustomerId,-4} {Truncate(c.FullName, 21),-22} {c.Phone,-14} {Truncate(c.Email, 27),-28} {Truncate(c.DeliveryAddress, 24),-24}");
            }
            Console.WriteLine(new string('-', header.Length));
        }

        private static void DisplayCoupons(List<Coupon>? coupons = null)
        {
            coupons ??= Service.GetAllCoupons();
            Console.WriteLine($"\n[Coupons ({coupons.Count})]");
            if (coupons.Count == 0)
            {
                Console.WriteLine("No coupons found.");
                return;
            }

            string header = $"{"ID",-4} {"Code",-14} {"Discount",-12} {"MinCart",-12} {"ValidFrom",-12} {"ValidTo",-12} {"Status",-10}";
            Console.WriteLine(header);
            Console.WriteLine(new string('-', header.Length));
            foreach (Coupon c in coupons)
            {
                string status = GetCouponStatusLabel(c);
                Console.WriteLine(
                    $"{c.CouponId,-4} {c.CouponCode,-14} {FormatCurrency(c.DiscountAmount),-12} {FormatCurrency(c.MinCartValue),-12} " +
                    $"{c.ValidFrom.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),-12} {c.ValidTo.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),-12} {status,-10}");
            }
            Console.WriteLine(new string('-', header.Length));
        }

        private static void DisplayRiders(List<Rider>? riders = null, string title = "[Riders]")
        {
            riders ??= Service.GetAllRiders();
            string headerTitle = title == "[Riders]" ? $"[Riders ({riders.Count})]" : title;
            Console.WriteLine($"\n{headerTitle}");
            if (riders.Count == 0)
            {
                Console.WriteLine("No riders found.");
                return;
            }

            string header = $"{"ID",-4} {"Full Name",-20} {"Phone",-14} {"Vehicle",-16} {"Status",-10}";
            Console.WriteLine(header);
            Console.WriteLine(new string('-', header.Length));
            foreach (Rider r in riders)
            {
                string status = r.IsAvailable ? "Available" : "Busy";
                Console.WriteLine($"{r.RiderId,-4} {Truncate(r.FullName, 19),-20} {r.Phone,-14} {r.VehicleNumber,-16} {status,-10}");
            }
            Console.WriteLine(new string('-', header.Length));
        }

        private static void DisplayOrders(
            List<Order>? orders = null,
            List<Customer>? customers = null,
            List<DarkStore>? stores = null,
            List<Rider>? riders = null,
            string? title = null)
        {
            orders ??= Service.GetAllOrders();
            Console.WriteLine($"\n{title ?? $"[Orders ({orders.Count})]"}");
            if (orders.Count == 0)
            {
                Console.WriteLine("No orders found.");
                return;
            }

            Dictionary<int, string> customerNames = (customers ?? Service.GetAllCustomers())
                .ToDictionary(c => c.CustomerId, c => c.FullName);
            Dictionary<int, string> storeNames = (stores ?? Service.GetAllDarkStores())
                .ToDictionary(s => s.StoreId, s => s.StoreName);
            Dictionary<int, string> riderNames = (riders ?? Service.GetAllRiders())
                .ToDictionary(r => r.RiderId, r => r.FullName);

            string header =
                $"{"ID",-4} {"Customer",-18} {"Store",-20} {"Rider",-16} {"Status",-15} {"SubTotal",-11} {"Disc",-10} {"Deliv",-9} {"GrandTotal",-11} {"Date",-10}";
            Console.WriteLine(header);
            Console.WriteLine(new string('-', header.Length));

            foreach (Order o in orders)
            {
                string custText = customerNames.TryGetValue(o.CustomerId, out string? cn)
                    ? $"#{o.CustomerId} {Truncate(cn, 13)}"
                    : $"#{o.CustomerId}";
                string storeText = storeNames.TryGetValue(o.StoreId, out string? sn)
                    ? $"#{o.StoreId} {Truncate(sn, 15)}"
                    : $"#{o.StoreId}";
                string riderText = o.RiderId.HasValue
                    ? (riderNames.TryGetValue(o.RiderId.Value, out string? rn)
                        ? $"#{o.RiderId.Value} {Truncate(rn, 11)}"
                        : $"#{o.RiderId.Value}")
                    : "-";

                Console.WriteLine(
                    $"{o.OrderId,-4} {Truncate(custText, 17),-18} {Truncate(storeText, 19),-20} {Truncate(riderText, 15),-16} " +
                    $"{o.Status,-15} {FormatCurrency(o.SubTotal),-11} {FormatCurrency(o.DiscountAmount),-10} {FormatCurrency(o.DeliveryFee),-9} " +
                    $"{FormatCurrency(o.GrandTotal),-11} {o.OrderDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),-10}");
            }
            Console.WriteLine(new string('-', header.Length));
        }

        private static string? PromptNextValidOrderStatus(Order order, List<Rider> riders)
        {
            Console.WriteLine($"\nSelected Order #{order.OrderId} | Current Status: {order.Status}");

            switch (order.Status)
            {
                case "Placed":
                    Console.WriteLine("Allowed Next Status:");
                    Console.WriteLine("  1. Packed (prepares order for dispatch)");
                    return PromptSingleTransition("Packed", "Enter 1 to mark as 'Packed' (or press Enter to cancel): ");

                case "Packed":
                    List<Rider> availableRiders = riders.Where(r => r.IsAvailable).ToList();
                    DisplayRiders(availableRiders, title: $"[Available Riders for Dispatch ({availableRiders.Count})]");
                    if (availableRiders.Count == 0)
                    {
                        Console.WriteLine("Warning: No riders are currently available. Transitioning to 'OutForDelivery' will trigger a business-rule error.");
                    }
                    else
                    {
                        Rider nextRider = availableRiders[0];
                        Console.WriteLine($"Next auto-assigned rider: #{nextRider.RiderId} {nextRider.FullName} ({nextRider.VehicleNumber})");
                    }

                    Console.WriteLine("Allowed Next Status:");
                    Console.WriteLine("  1. OutForDelivery (assigns available rider)");
                    return PromptSingleTransition("OutForDelivery", "Enter 1 to mark as 'OutForDelivery' (or press Enter to cancel): ");

                case "OutForDelivery":
                    string assignedRiderText = order.RiderId.HasValue
                        ? $"Rider #{order.RiderId.Value}"
                        : "None";
                    Rider? rider = order.RiderId.HasValue
                        ? riders.FirstOrDefault(r => r.RiderId == order.RiderId.Value)
                        : null;
                    if (rider is not null)
                    {
                        assignedRiderText = $"#{rider.RiderId} {rider.FullName} ({rider.VehicleNumber})";
                    }

                    Console.WriteLine($"Assigned Rider: {assignedRiderText}");
                    Console.WriteLine("Allowed Next Status:");
                    Console.WriteLine("  1. Delivered (completes delivery and releases rider)");
                    return PromptSingleTransition("Delivered", "Enter 1 to mark as 'Delivered' (or press Enter to cancel): ");

                default:
                    throw new InvalidOrderStateException($"Order {order.OrderId} is in '{order.Status}' state and cannot be updated.");
            }
        }

        private static string? PromptSingleTransition(string targetStatus, string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine();
                if (input is null || string.IsNullOrWhiteSpace(input) || IsCancelKeyword(input))
                {
                    return null;
                }

                string trimmed = input.Trim();
                if (trimmed == "1" || trimmed.Equals(targetStatus, StringComparison.OrdinalIgnoreCase))
                {
                    return targetStatus;
                }

                Console.WriteLine($"Invalid selection. Enter 1 for '{targetStatus}', or press Enter to cancel.");
            }
        }

        private static void PrintCartSummary(List<CartItemRequest> cart, Dictionary<int, Product> productLookup)
        {
            Console.WriteLine("\n[Current Cart Summary]");
            Console.WriteLine(new string('-', 62));
            foreach (CartItemRequest item in cart)
            {
                if (productLookup.TryGetValue(item.ProductId, out Product? product))
                {
                    decimal lineEst = product.UnitPrice * item.Quantity;
                    Console.WriteLine($"  - #{item.ProductId} {Truncate(product.ProductName, 28),-28} x {item.Quantity,-4} = {FormatCurrency(lineEst)}");
                }
                else
                {
                    Console.WriteLine($"  - ProductId #{item.ProductId} x {item.Quantity}");
                }
            }
            decimal estimatedSubTotal = CalculateEstimatedSubTotal(cart, productLookup);
            Console.WriteLine(new string('-', 62));
            Console.WriteLine($"  Estimated SubTotal: {FormatCurrency(estimatedSubTotal)}");
        }

        private static decimal CalculateEstimatedSubTotal(List<CartItemRequest> cart, Dictionary<int, Product> productLookup)
        {
            decimal total = 0.00m;
            foreach (CartItemRequest item in cart)
            {
                if (productLookup.TryGetValue(item.ProductId, out Product? product))
                {
                    total += product.UnitPrice * item.Quantity;
                }
            }
            return total;
        }

        private static void PrintOrderReceipt(
            Order order,
            List<OrderItem> orderItems,
            Customer? customer,
            DarkStore? store,
            string? couponCode,
            Dictionary<int, Product> productLookup)
        {
            Console.WriteLine();
            Console.WriteLine("================================== ORDER RECEIPT ==================================");
            Console.WriteLine($"  Order ID    : #{order.OrderId}");
            Console.WriteLine($"  Order Date  : {order.OrderDate.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}");
            Console.WriteLine($"  Status      : {order.Status}");
            Console.WriteLine($"  Customer    : {(customer is not null ? $"#{customer.CustomerId} {customer.FullName}" : $"#{order.CustomerId}")}");
            Console.WriteLine($"  Dark Store  : {(store is not null ? $"#{store.StoreId} {store.StoreName} ({store.City})" : $"#{order.StoreId}")}");
            if (!string.IsNullOrWhiteSpace(couponCode))
            {
                Console.WriteLine($"  Coupon Used : {couponCode.ToUpperInvariant()}");
            }

            Console.WriteLine("-----------------------------------------------------------------------------------");
            Console.WriteLine($"{"ItemId",-7} {"ProdId",-7} {"Product",-28} {"BatchId",-8} {"Qty",-5} {"UnitPrice",-12} {"LineTotal",-12}");
            Console.WriteLine(new string('-', 83));

            foreach (OrderItem item in orderItems)
            {
                string productName = productLookup.TryGetValue(item.ProductId, out Product? p)
                    ? p.ProductName
                    : $"Product #{item.ProductId}";

                Console.WriteLine(
                    $"{item.OrderItemId,-7} {item.ProductId,-7} {Truncate(productName, 27),-28} {item.BatchId,-8} " +
                    $"{item.Quantity,-5} {FormatCurrency(item.UnitPrice),-12} {FormatCurrency(item.LineTotal),-12}");
            }

            Console.WriteLine(new string('-', 83));
            Console.WriteLine($"  {"SubTotal",-16}: {FormatCurrency(order.SubTotal)}");
            Console.WriteLine($"  {"DiscountAmount",-16}: -{FormatCurrency(order.DiscountAmount)}");
            string deliveryNote = order.DeliveryFee == 0.00m ? " (Free delivery >= Rs. 500.00)" : string.Empty;
            Console.WriteLine($"  {"DeliveryFee",-16}: {FormatCurrency(order.DeliveryFee)}{deliveryNote}");
            Console.WriteLine($"  {"GrandTotal",-16}: {FormatCurrency(order.GrandTotal)}");
            Console.WriteLine("-----------------------------------------------------------------------------------");
            Console.WriteLine("  FEFO Batches Deducted:");
            foreach (OrderItem item in orderItems)
            {
                Console.WriteLine($"    - BatchId #{item.BatchId} (Product #{item.ProductId}): -{item.Quantity} units");
            }
            Console.WriteLine("===================================================================================");
        }

        private static bool IsCouponUsableToday(Coupon coupon)
        {
            DateTime today = DateTime.Today;
            return coupon.IsActive && today >= coupon.ValidFrom.Date && today <= coupon.ValidTo.Date;
        }

        private static string GetCouponStatusLabel(Coupon coupon)
        {
            if (!coupon.IsActive)
            {
                return "[INACTIVE]";
            }

            DateTime today = DateTime.Today;
            if (today < coupon.ValidFrom.Date)
            {
                return "[UPCOMING]";
            }

            if (today > coupon.ValidTo.Date)
            {
                return "[EXPIRED]";
            }

            return "[ACTIVE]";
        }

        private static void PrintSectionHeader(string title)
        {
            Console.WriteLine();
            Console.WriteLine("===================================================================================");
            Console.WriteLine($"  {title}");
            Console.WriteLine("===================================================================================");
        }

        private static void PrintCancelled()
        {
            Console.WriteLine("\nAction cancelled. Returning to main menu.");
        }

        private static void PauseForUser()
        {
            Console.Write("\nPress Enter to continue...");
            Console.ReadLine();
        }

        private static void PrintSqlError(SqlException ex)
        {
            if (ex.Number == 2627 || ex.Number == 2601)
            {
                Console.WriteLine($"\n[Database Error] Duplicate record detected: a matching unique entry already exists. ({ex.Message})");
                return;
            }

            Console.WriteLine($"\n[Database Error] {ex.Message}");
        }

        private static string? ReadRequiredString(string prompt, bool allowEmptyToCancel = false)
        {
            while (true)
            {
                Console.Write(prompt);
                string? raw = Console.ReadLine();
                if (raw is null || IsCancelKeyword(raw))
                {
                    return null;
                }

                string trimmed = raw.Trim();
                if (!string.IsNullOrWhiteSpace(trimmed))
                {
                    return trimmed;
                }

                if (allowEmptyToCancel)
                {
                    return null;
                }

                Console.WriteLine("Input cannot be empty. Please enter a value (or type 'cancel' to go back).");
            }
        }

        private static int? ReadPositiveInt(string prompt, bool allowEmptyToCancel = false)
        {
            while (true)
            {
                Console.Write(prompt);
                string? raw = Console.ReadLine();
                if (raw is null || IsCancelKeyword(raw))
                {
                    return null;
                }

                string trimmed = raw.Trim();
                if (string.IsNullOrWhiteSpace(trimmed))
                {
                    if (allowEmptyToCancel)
                    {
                        return null;
                    }

                    Console.WriteLine("Input cannot be empty. Enter a positive whole number (or type 'cancel' to go back).");
                    continue;
                }

                if (int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) && value > 0)
                {
                    return value;
                }

                Console.WriteLine("Invalid number. Please enter a positive whole number greater than 0 (or type 'cancel' to go back).");
            }
        }

        private static int? ReadNonNegativeInt(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? raw = Console.ReadLine();
                if (raw is null || IsCancelKeyword(raw))
                {
                    return null;
                }

                string trimmed = raw.Trim();
                if (string.IsNullOrWhiteSpace(trimmed))
                {
                    Console.WriteLine("Input cannot be empty. Enter 0 or a positive whole number (or type 'cancel' to go back).");
                    continue;
                }

                if (int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) && value >= 0)
                {
                    return value;
                }

                Console.WriteLine("Invalid number. Please enter 0 or a positive whole number (or type 'cancel' to go back).");
            }
        }

        private static decimal? ReadNonNegativeDecimal(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? raw = Console.ReadLine();
                if (raw is null || IsCancelKeyword(raw))
                {
                    return null;
                }

                string trimmed = raw.Trim();
                if (string.IsNullOrWhiteSpace(trimmed))
                {
                    Console.WriteLine("Input cannot be empty. Enter a valid amount >= 0.00 (or type 'cancel' to go back).");
                    continue;
                }

                if (decimal.TryParse(trimmed, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal value) && value >= 0m)
                {
                    return value;
                }

                Console.WriteLine("Invalid amount. Please enter a valid non-negative decimal like 99.50 (or type 'cancel' to go back).");
            }
        }

        private static DateTime? ReadDate(string prompt, DateTime? defaultOnEmpty = null)
        {
            while (true)
            {
                Console.Write(prompt);
                string? raw = Console.ReadLine();
                if (raw is null || IsCancelKeyword(raw))
                {
                    return null;
                }

                string trimmed = raw.Trim();
                if (string.IsNullOrWhiteSpace(trimmed))
                {
                    if (defaultOnEmpty.HasValue)
                    {
                        return defaultOnEmpty.Value.Date;
                    }

                    Console.WriteLine("Date cannot be empty. Please use YYYY-MM-DD format (or type 'cancel' to go back).");
                    continue;
                }

                if (DateTime.TryParseExact(trimmed, DateInputFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime value))
                {
                    return value.Date;
                }

                Console.WriteLine("Invalid date format. Please use YYYY-MM-DD (e.g., 2026-12-31) or type 'cancel' to go back.");
            }
        }

        private static bool? ReadYesNo(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? raw = Console.ReadLine();
                if (raw is null || IsCancelKeyword(raw))
                {
                    return null;
                }

                string input = raw.Trim().ToLowerInvariant();
                if (input == "y" || input == "yes")
                {
                    return true;
                }

                if (input == "n" || input == "no")
                {
                    return false;
                }

                Console.WriteLine("Please enter 'y' or 'n' (or type 'cancel' to go back).");
            }
        }

        private static bool IsCancelKeyword(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return false;
            }

            string normalized = input.Trim();
            return normalized.Equals("cancel", StringComparison.OrdinalIgnoreCase)
                || normalized.Equals("back", StringComparison.OrdinalIgnoreCase);
        }

        private static string FormatCurrency(decimal amount)
        {
            return $"Rs. {amount.ToString("F2", CultureInfo.InvariantCulture)}";
        }

        private static string Truncate(string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
            {
                return value;
            }

            if (maxLength <= 2)
            {
                return value[..maxLength];
            }

            return value[..(maxLength - 2)] + "..";
        }
    }
}
