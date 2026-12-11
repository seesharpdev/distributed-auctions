# Distributed Auctions

A distributed auction system built with ASP.NET Core, implementing clean architecture with domain-driven design principles.

## Build Status

![CI](https://github.com/seesharpdev/distributed-auctions/workflows/CI/badge.svg)

## Architecture

- **Domain Layer**: Core domain entities (Auction, Lot, Bid, Vehicle) with business logic
- **Application Layer**: Services, DTOs, and Unit of Work pattern
- **Infrastructure Layer**: In-memory repositories, sequence generators
- **API Layer**: RESTful endpoints with API key authentication

## Features

- Auction and lot management
- Bid placement with optimistic concurrency control
- Partner API with API key authentication
- Real-time event broadcasting via Kafka
- Unit of Work pattern with optimistic concurrency

## Getting Started

```bash
dotnet restore DistributedAuctions.sln
dotnet build DistributedAuctions.sln
dotnet test DistributedAuctions.sln
```

## API Endpoints

| Controller | Endpoints | Authentication |
|------------|-----------|----------------|
| AuctionsController | GET/POST /api/auctions | X-Api-Key |
| LotsController | GET/POST /api/lots, POST /api/lots/{id}/bids | X-Api-Key, X-Bidder-Id |
| PartnerController | POST /api/partners/bids | X-Partner-Id, X-Partner-Key |

## Testing

Run all tests:
```bash
dotnet test DistributedAuctions.sln --configuration Release
```

## CI Pipeline

The CI pipeline runs on every push and pull request to `main`:
- Restores dependencies
- Builds the solution in Release configuration
- Runs all unit and integration tests
- Uploads test coverage reports as artifacts

## License

MIT