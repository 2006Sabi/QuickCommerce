# Entity-Relationship Diagram (3NF) — Quickecommerce

This document describes the normalized (3NF) relational schema for the `Quickecommerce` SQL Server database defined in [`sql/01_schema.sql`](../sql/01_schema.sql).

## Mermaid ER Diagram

> Tip: You can preview this diagram in VS Code, GitHub, or paste the `mermaid` block into [Mermaid Live Editor](https://mermaid.live/) to export `ER_Diagram.png`.

```mermaid
erDiagram
    DarkStores {
        int StoreId PK
        nvarchar StoreName UK
        nvarchar City UK
        nvarchar Address
        bit IsActive
    }

    Products {
        int ProductId PK
        nvarchar ProductName UK
        nvarchar Category
        decimal UnitPrice
        int ReorderLevel
    }

    StockBatches {
        int BatchId PK
        int StoreId FK
        int ProductId FK
        int QuantityAvailable
        decimal UnitCost
        date ExpiryDate
        date ReceivedDate
    }

    Customers {
        int CustomerId PK
        nvarchar FullName
        nvarchar Phone UK
        nvarchar Email UK
        nvarchar DeliveryAddress
    }

    Coupons {
        int CouponId PK
        nvarchar CouponCode UK
        decimal DiscountAmount
        decimal MinCartValue
        date ValidFrom
        date ValidTo
        bit IsActive
    }

    Riders {
        int RiderId PK
        nvarchar FullName
        nvarchar Phone UK
        nvarchar VehicleNumber UK
        bit IsAvailable
    }

    Orders {
        int OrderId PK
        int CustomerId FK
        int StoreId FK
        int RiderId FK
        int CouponId FK
        datetime2 OrderDate
        nvarchar Status
        decimal SubTotal
        decimal DiscountAmount
        decimal DeliveryFee
        decimal GrandTotal
    }

    OrderItems {
        int OrderItemId PK
        int OrderId FK
        int ProductId FK
        int BatchId FK
        int Quantity
        decimal UnitPrice
        decimal LineTotal
    }

    DarkStores ||--o{ StockBatches : "holds"
    Products ||--o{ StockBatches : "stocked as"
    DarkStores ||--o{ Orders : "fulfils"
    Customers ||--o{ Orders : "places"
    Riders |o--o{ Orders : "assigned to"
    Coupons |o--o{ Orders : "applied to"
    Orders ||--|{ OrderItems : "contains"
    Products ||--o{ OrderItems : "line item for"
    StockBatches ||--o{ OrderItems : "deducted from"
```

## Schema Summary & Cardinalities

| Table | Primary Key | Foreign Keys | Key Constraints & Notes |
| --- | --- | --- | --- |
| `DarkStores` | `StoreId` | — | `UNIQUE (StoreName, City)` |
| `Products` | `ProductId` | — | `UNIQUE (ProductName)`, `UnitPrice >= 0`, `ReorderLevel >= 0` |
| `StockBatches` | `BatchId` | `StoreId -> DarkStores`, `ProductId -> Products` | `QuantityAvailable >= 0`, `UnitCost >= 0` |
| `Customers` | `CustomerId` | — | `UNIQUE (Phone)`, `UNIQUE (Email)` |
| `Coupons` | `CouponId` | — | `UNIQUE (CouponCode)`, `DiscountAmount >= 0`, `MinCartValue >= 0` |
| `Riders` | `RiderId` | — | `UNIQUE (Phone)`, `UNIQUE (VehicleNumber)` |
| `Orders` | `OrderId` | `CustomerId -> Customers`, `StoreId -> DarkStores`, `RiderId -> Riders` (nullable), `CouponId -> Coupons` (nullable) | `Status IN ('Placed','Packed','OutForDelivery','Delivered','Cancelled')`, monetary checks `>= 0` |
| `OrderItems` | `OrderItemId` | `OrderId -> Orders`, `ProductId -> Products`, `BatchId -> StockBatches` | `Quantity > 0`, `UnitPrice >= 0`, `LineTotal >= 0` |

## Database View

- **`vw_StoreInventorySummary`**: Aggregates `StockBatches` joined with `DarkStores` and `Products` per store and product, separating `ValidStockQuantity` (`ExpiryDate > CAST(GETDATE() AS DATE)`) from `ExpiredStockQuantity` and `ExpiredStockValue` (`ExpiryDate <= CAST(GETDATE() AS DATE)`).
