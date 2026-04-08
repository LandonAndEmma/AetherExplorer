# Performance Benchmark Scenarios

Use these scenarios to validate performance regressions before release:

1. Open directory with 10,000 entries and measure first interactive render time.
2. Open directory with 50,000 entries and verify scrolling remains responsive.
3. Open directory with 100,000 entries and verify progressive listing works without UI freeze.
4. Run recursive search with regex enabled over a Linux source tree and record elapsed time.
5. Copy/move a mixed folder tree (>1 GB) and validate operation progress updates every 500 ms.

Suggested commands:

- `dotnet build -c Release`
- `dotnet test --no-restore`
- `./build.sh Release`
