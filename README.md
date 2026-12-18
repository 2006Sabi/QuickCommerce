# Quick-Commerce Dark Store Inventory and Fulfilment

## Project Overview

The **Quick-Commerce Dark Store Inventory and Fulfilment** system is a .NET 8 C# console application and modular NUnit 4 integration test suite backed by Microsoft SQL Server (`Quickecommerce`). Designed around hyper-local dark-store micro-fulfilment operations, it manages multi-batch perishable inventory, **FEFO (First-Expired, First-Out)** batch allocation, strict expired-batch rejection, coupon validation, transactional order placement and cancellation, rider dispatch lifecycle management, 30-day sales-driven restock suggestions (`FR5`), and operational reporting (`R1`–`R3`).

---

## Final Project Structure

```text
QuickCommerceCapstone/
├── QuickCommerceCapstone.sln                       # Visual Studio / .NET solution linking app & tests
├── README.md                                       # Quick-start setup, commands, coverage & submission guide
├── docs/
│   ├── ER_Diagram.md                               # 3NF Mermaid ER diagram & schema cardinalities
│   ├── PROJECT_REPORT.md                           # Complete technical report & code reference
│   └── SPRINT_PLAN.md                              # Sprint 1–3 execution log & evaluation checklist
├── sql/
│   ├── 01_schema.sql                               # Quickecommerce DB, 8 3NF tables, constraints & view
│   ├── 02_seed_data.sql                            # Seed data (5 stores, 8 products, 25 batches, 16 orders)
│   └── 03_reports.sql                              # Standalone R1 (Low Stock), R2 (Expired), R3 (Best Sellers)
├── QuickCommerceApp/
│   ├── QuickCommerceApp.csproj                     # .NET 8 console executable (StartupObject: MainModule)
│   ├── appsettings.json                            # SQL Server connection string & command timeout config
│   ├── Entity/                                     # 8 domain classes (DarkStore, Product, StockBatch, etc.)
│   ├── Exceptions/                                 # QuickCommerceException + 5 specialized exceptions
│   ├── Util/                                       # DbPropertyReader & DbConnectionUtil
│   ├── Dao/                                        # IDarkStoreService, 6 DTO records & DarkStoreServiceImpl
│   └── Main/                                       # MainModule interactive console UI (Options 0–10)
├── QuickCommerceApp.Tests/
│   ├── QuickCommerceApp.Tests.csproj               # NUnit 4 + Coverlet test project
│   ├── appsettings.json                            # Test SQL Server connection configuration
│   ├── Helpers/
│   │   └── TestDataHelper.cs                       # Isolated test fixtures, rider snapshot & TearDown cleanup
│   ├── BusinessRulesTests.cs                       # 11 tests: TC01–TC04 (BR1–BR4 & boundary cases)
│   ├── OrderLifecycleAndReportsTests.cs            # 7 tests: TC05–TC06, delivery threshold & R1–R3 reports
│   ├── ExceptionAndDemoScenariosTests.cs           # 5 tests: TC07–TC08, Demo A1/A2 & FR5 restock logic
│   └── CrudAndEntityCoverageTests.cs               # 2 tests: FR1 CRUD checks, entities, exceptions & config
└── CoverageReport/
    ├── Summary.txt                                 # ReportGenerator Cobertura text summary (98.9% line)
    └── index.html                                  # Interactive HTML coverage dashboard
```

---

## Technology Stack

| Layer / Tool | Technology & Version | Purpose |
| --- | --- | --- |
| Runtime & Language | .NET 8 (`net8.0`), C# 12+ | Application runtime, records, target-typed `new()`, nullable reference types |
| Database | Microsoft SQL Server (`Quickecommerce`) | 3NF relational storage, `CHECK`/`UNIQUE`/`FK` constraints, `vw_StoreInventorySummary` |
| Data Access | `Microsoft.Data.SqlClient` (`5.2.2`) | Parameterized ADO.NET queries, `SqlTransaction`, `UPDLOCK`/`ROWLOCK` concurrency |
| Configuration | `Microsoft.Extensions.Configuration.Json` (`8.0.1`) | Externalized `appsettings.json` connection string & `CommandTimeoutSeconds` |
| Testing Framework | NUnit (`4.2.2`), `NUnit3TestAdapter` (`4.6.0`), `Microsoft.NET.Test.Sdk` (`17.11.1`) | 25 automated integration & boundary tests |
| Code Coverage | `coverlet.collector` (`6.0.4`), `ReportGenerator` (`5.6.3.0`) | Cobertura coverage collection & HTML/TextSummary reporting |

---

## Quick Setup & Execution Steps

### 1. SQL Server Script Execution Order

Ensure your SQL Server instance is running and execute the scripts in [`sql/`](sql/) in order using **SSMS** or `sqlcmd`:

1. [`sql/01_schema.sql`](sql/01_schema.sql) — Creates the `Quickecommerce` database (if missing), all 8 normalized tables with constraints, and the `vw_StoreInventorySummary` view.
2. [`sql/02_seed_data.sql`](sql/02_seed_data.sql) — Seeds 5 dark stores, 8 products, 6 customers, 6 coupons, 6 riders, 25 stock batches (including expired and staggered-expiry batches), and 16 orders with 31 order items.
3. [`sql/03_reports.sql`](sql/03_reports.sql) *(optional verification)* — Executes standalone reporting queries `R1` (Low Stock), `R2` (Expired Stock Value), and `R3` (Best-Selling Products).

```powershell
sqlcmd -S "LAPTOP-DEE60QEQ\MSSQLSERVER01" -E -C -i "sql\01_schema.sql"
sqlcmd -S "LAPTOP-DEE60QEQ\MSSQLSERVER01" -E -C -i "sql\02_seed_data.sql"
sqlcmd -S "LAPTOP-DEE60QEQ\MSSQLSERVER01" -E -C -i "sql\03_reports.sql"
```

### 2. `appsettings.json` Configuration Template

Both [`QuickCommerceApp/appsettings.json`](QuickCommerceApp/appsettings.json) and [`QuickCommerceApp.Tests/appsettings.json`](QuickCommerceApp.Tests/appsettings.json) are configured with `<CopyToOutputDirectory>Always</CopyToOutputDirectory>`. Ensure both point to your SQL Server `Quickecommerce` database:

```json
{
  "ConnectionStrings": {
    "QuickCommerce": "Server=LAPTOP-DEE60QEQ\\MSSQLSERVER01;Database=Quickecommerce;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;"
  },
  "QuickCommerce": {
    "CommandTimeoutSeconds": 30,
    "Mode": "SqlServer"
  }
}
```

> **Note:** Update `Server=...` if your local SQL Server instance name differs, and ensure `Database=Quickecommerce` matches the database created by `sql/01_schema.sql`.

### 3. Build & Run Commands

From the `QuickCommerceCapstone` root directory:

```powershell
# Build the solution (QuickCommerceApp + QuickCommerceApp.Tests)
dotnet build QuickCommerceCapstone.sln

# Run the interactive console application
dotnet run --project QuickCommerceApp
```

### 4. Testing & Coverage Commands

From the `QuickCommerceCapstone` root directory:

```powershell
# Run all 25 NUnit tests
dotnet test QuickCommerceCapstone.sln

# Run tests with detailed console output
dotnet test QuickCommerceCapstone.sln --logger "console;verbosity=detailed"

# Collect Cobertura XML coverage metrics
dotnet test QuickCommerceCapstone.sln --collect:"XPlat Code Coverage"

# Generate HTML & TextSummary coverage report (requires dotnet-reportgenerator-globaltool)
reportgenerator `
  -reports:"QuickCommerceApp.Tests\TestResults\*\coverage.cobertura.xml" `
  -targetdir:"CoverageReport" `
  -reporttypes:"Html;TextSummary"
```

---

## Final Test & Coverage Highlights

From [`CoverageReport/Summary.txt`](CoverageReport/Summary.txt) (generated on `17-12-2026 - 10:17:19` via Cobertura / ReportGenerator `5.6.3.0`):

- **Test Execution:** **25 passing tests**, **0 failed**, **0 skipped** across 4 test fixtures inheriting from `TestDataHelper`.
- **Line Coverage:** **98.9%** (`1017` of `1028` coverable lines covered; `11` uncovered)
- **Branch Coverage:** **96%** (`144` of `150` branches covered)
- **Method Coverage:** **99.5%** (`231` of `232` methods covered; `97.8%` full method coverage)
- **Console UI Exclusion:** `QuickCommerceApp.Main.MainModule` is marked with `[ExcludeFromCodeCoverage]` so coverage accurately measures all testable business logic, data access, entities, exceptions, and utilities (far exceeding the 70% target).

| Test Fixture | Count | Coverage Scope |
| --- | --- | --- |
| `BusinessRulesTests.cs` | 11 | `TC01`–`TC04`: FEFO allocation (`BR1`), expiry boundary & skip (`BR2`), stock limits & rollback (`BR3`), coupon rules & cap (`BR4`) |
| `OrderLifecycleAndReportsTests.cs` | 7 | `TC05`–`TC06`: Order state machine, rider claim/release, `500.00` free-delivery boundary, `decimal` accuracy, `R1`–`R3` reports |
| `ExceptionAndDemoScenariosTests.cs` | 5 | `TC07`–`TC08`, `DemoA1`, `DemoA2`, `FR5`: `EntityNotFoundException`, input validation, end-to-end FEFO/cancel flows, 30-day restock projection |
| `CrudAndEntityCoverageTests.cs` | 2 | `FR1` catalog CRUD positive/negative/duplicate checks, entity constructors/properties, exception constructors, `DbPropertyReader` |

---

## Documentation Links

- [**Complete Technical Project Report (`docs/PROJECT_REPORT.md`)**](docs/PROJECT_REPORT.md) — Full problem statement, FR/NFR specification, 3NF database design, complete code reference, business rules, test matrix, coverage breakdown, and Demo `A1`/`A2` walkthroughs.
- [**Sprint Execution & Deliverables Log (`docs/SPRINT_PLAN.md`)**](docs/SPRINT_PLAN.md) — Sprint 1–3 tracking (`S1-01` to `S3-05`), ceremony summaries, and 100-mark evaluation rubric mapping.
- [**Entity-Relationship Diagram (`docs/ER_Diagram.md`)**](docs/ER_Diagram.md) — Mermaid 3NF ER diagram, table constraints, and `vw_StoreInventorySummary` view summary.

---

## Assumptions Made

1. **SQL Server Track Mapping:** This implementation targets the **SQL Server (`Microsoft.Data.SqlClient`)** track using database `Quickecommerce` and externalized configuration in `appsettings.json` (`ConnectionStrings:QuickCommerce` and `QuickCommerce:CommandTimeoutSeconds = 30`).
2. **Expiry Boundary (`BR2`):** A stock batch is treated as expired when `ExpiryDate <= CAST(GETDATE() AS DATE)` (aligned across `sql/01_schema.sql`, `sql/03_reports.sql`, `DarkStoreServiceImpl.AddStockBatch`, and `DarkStoreServiceImpl.GetValidFefoBatches`). Only batches with `ExpiryDate > Today` are eligible for order allocation.
3. **Delivery Fee & Coupon Thresholds (`BR4`):** Orders with `SubTotal >= 500.00m` qualify for free delivery (`0.00m`); orders below `500.00m` incur a flat `25.00m` delivery fee. Active coupons within `[ValidFrom, ValidTo]` meeting `SubTotal >= MinCartValue` apply `Math.Min(DiscountAmount, SubTotal)`.
4. **Restock Suggestion Formula (`FR5`):** For store-product pairs where `ValidStockQuantity < ReorderLevel` in `vw_StoreInventorySummary`, 30-day non-cancelled sales compute `AvgDailySales = Math.Round(UnitsSoldLast30Days / 30.0m, 2)`, `Deficit = ReorderLevel - ValidStockQuantity`, and `SuggestedReorderQuantity = Math.Max(Deficit, Deficit + (int)Math.Ceiling(AvgDailySales * 7))`.
5. **`[ExcludeFromCodeCoverage]` on `MainModule`:** Interactive `Console.ReadLine()` / `Console.WriteLine()` loops in `QuickCommerceApp.Main.MainModule` are excluded via `[ExcludeFromCodeCoverage]` so Cobertura metrics evaluate domain entities, custom exceptions, configuration utilities, and `DarkStoreServiceImpl` without console I/O skew.

---

## AI Assistance Disclosure

Portions of the modular NUnit test suite (`Helpers/TestDataHelper.cs`, `BusinessRulesTests.cs`, `OrderLifecycleAndReportsTests.cs`, `ExceptionAndDemoScenariosTests.cs`, `CrudAndEntityCoverageTests.cs`), solution configuration (`QuickCommerceCapstone.sln`), and documentation (`README.md`, `docs/ER_Diagram.md`, `docs/PROJECT_REPORT.md`, `docs/SPRINT_PLAN.md`) were drafted with AI coding assistance and verified against the actual source files, SQL scripts, and Cobertura coverage output generated by the project's test suite.
