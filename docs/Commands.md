1. Build the Solution:
    cd e:\Ecommerce\QuickCommerceCapstone
    dotnet build QuickCommerceCapstone.sln

2. Run the Console Application
    dotnet run --project QuickCommerceApp/QuickCommerceApp.csproj

3. Run All 25 NUnit Tests
    dotnet test QuickCommerceCapstone.sln --logger "console;verbosity=detailed"

4. Generate & Open the Code Coverage Report
    dotnet test QuickCommerceCapstone.sln --collect:"XPlat Code Coverage" --results-directory ./TestResul    ts
reportgenerator -reports:"./TestResults/**/coverage.cobertura.xml" -targetdir:"./CoverageReport" -reporttypes:"Html;TextSummary"
    Get-Content ./CoverageReport/Summary    .txt
    Start-Process ./CoverageReport/index.html

