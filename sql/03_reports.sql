USE Quickecommerce;
GO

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
ORDER BY ds.StoreId ASC, DeficitQuantity DESC;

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
ORDER BY ExpiredStockValue DESC;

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
ORDER BY ds.StoreId ASC, TotalUnitsSold DESC, TotalRevenue DESC;
GO
