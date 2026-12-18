using QuickCommerceApp.Entity;

namespace QuickCommerceApp.Dao
{
    public record CartItemRequest(int ProductId, int Quantity);

    public record StockBatchView(
        int BatchId,
        int StoreId,
        string StoreName,
        int ProductId,
        string ProductName,
        int QuantityAvailable,
        decimal UnitCost,
        DateTime ExpiryDate,
        DateTime ReceivedDate,
        bool IsExpired);

    public record RestockSuggestion(
        int StoreId,
        string StoreName,
        int ProductId,
        string ProductName,
        int ReorderLevel,
        int ValidStockQuantity,
        int UnitsSoldLast30Days,
        decimal AvgDailySales,
        int SuggestedReorderQuantity);

    public record LowStockReportItem(
        int StoreId,
        string StoreName,
        string City,
        int ProductId,
        string ProductName,
        string Category,
        int ReorderLevel,
        int ValidStockQuantity,
        int DeficitQuantity);

    public record ExpiredStockReportItem(
        int StoreId,
        string StoreName,
        string City,
        int ProductId,
        string ProductName,
        int ExpiredUnits,
        decimal ExpiredStockValue);

    public record BestSellingProductReportItem(
        int StoreId,
        string StoreName,
        string City,
        int ProductId,
        string ProductName,
        string Category,
        int TotalUnitsSold,
        decimal TotalRevenue);

    public interface IDarkStoreService
    {
        List<DarkStore> GetAllDarkStores();
        List<Product> GetAllProducts();
        List<StockBatch> GetAllStockBatches();
        List<StockBatchView> GetStockBatchViews();
        List<Customer> GetAllCustomers();
        List<Coupon> GetAllCoupons();
        List<Rider> GetAllRiders();
        List<Order> GetAllOrders();
        List<OrderItem> GetOrderItemsByOrderId(int orderId);

        int AddDarkStore(DarkStore store);
        int AddProduct(Product product);
        int AddStockBatch(StockBatch batch);

        Order PlaceOrder(int customerId, int storeId, List<CartItemRequest> items, string? couponCode);
        Order UpdateOrderStatus(int orderId, string newStatus);
        Order CancelOrder(int orderId);

        List<RestockSuggestion> GetRestockSuggestions();
        List<LowStockReportItem> GetLowStockReport();
        List<ExpiredStockReportItem> GetExpiredStockReport();
        List<BestSellingProductReportItem> GetBestSellingProductsReport();
    }
}
