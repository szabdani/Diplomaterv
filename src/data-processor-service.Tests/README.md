# data-processor-service.Tests (xUnit)

Unit tests for the [data-processor-service](../data-processor-service/README.md).
They cover the pure, deterministic parts of the ETL:
- DTO -> warehouse mappers
- Payload parsing/normalization
- Cross-source matchers
The tests don't use a database or message broker, so the suite runs in well under a second.

See the [root README](../../README.md) for the overall architecture.

## What is tested

The ETL is structured so that the logic worth testing is pure: 
- Mappers take a DTO and return a warehouse row
- Matchers take names/ids and return a match
- Parsers take a raw string and return a clean value
These need no database, so the tests construct inputs directly and assert the output.

| Area | Files |
|---|---|
| Wyscout dimension/fact mappers | `Mappers/CompetitionMapperTests.cs`, `TeamMapperTests.cs`, `PlayerMapperTests.cs`, `PositionMapperTests.cs`, `MatchMapperTests.cs`, `MatchEventMapperTests.cs` |
| Transfermarkt fact mappers + enrichment | `Mappers/MarketValueTests.cs`, `TransferTests.cs`, `InjuryTests.cs`, `PlayerEnrichmentTests.cs` |
| Capology salary mapping + wage parsing | `Mappers/SalaryMapperTests.cs`, `Mappers/WageParserTests.cs` |
| Cross-source matchers | `WyscoutPlayerMatcherTests.cs` (Transfermarkt→player), `CapologyClubMatcherTests.cs` (Capology slug→team) |
| Payload parsing / quirks | `WyscoutPayloadTests.cs`, `TransfermarktPayloadTests.cs`, `FlexibleNullableIntConverterTests.cs` |

Tests use lightweight fakes for the matcher candidate interfaces
(`IPlayerMatchCandidate`, `IClubMatchCandidate`),
so no warehouse data is needed to exercise the matching logic.

## Running
Only requires the .NET 10 SDK. No database or other running services.

```bash
cd src/data-processor-service.Tests
dotnet test
```

The project references the worker project directly (DataProcessor.csproj),
so a plain dotnet test builds both and runs the whole suite.
Requires the .NET 10 SDK; no database or running services.