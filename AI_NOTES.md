# AI Usage Notes

## 1. AI Tools Used

- **Claude.ai:** Used for architectural guidance, understanding some technical concepts and troubleshooting.
- **GitHub Copilot:** Used for assistance with test implementation and code suggestions.

## 2. How AI Was Used

AI assistance was used during development for:

- Discussing application architecture and separation of responsibilities.
- Reviewing implementation options for database access and translation providers.
- Identifying potential edge cases and error-handling scenarios.
- Discussing resilience strategies, including timeouts and retry behavior.
- Developing unit and integration testing approaches.
- Adding Health check endpoints.
- Reviewing configuration and documentation.

## 3. Accepted Suggestions

- Using Entity Framework Core for database access and migrations.
- Using ASP.NET Core centralized exception handling and ProblemDetails.
- Using HttpClientFactory and Microsoft.Extensions.Http.Resilience for HTTP resilience.
- Using WebApplicationFactory for API integration testing.
- Adding health-check endpoints for application liveness and database readiness.

## 4. Modified Suggestions

- Adjusted the resilience configuration to disable automatic retries for unsafe HTTP methods, including POST, to avoid unintentionally repeating translation requests.
- Used separate custom exception classes for different translation provider failure scenarios.
- Added database provider selection through configuration to support SQLite locally and SQL Server as an alternative.

## 5. Important Design Decisions

- Added configurable database provider selection for SQLite and SQL Server.
- Created a `TranslationDbContext` to manage database entities and mappings.
- Used EF Core migrations to manage database schema changes.
- Used dependency injection to keep HTTP handling separate from business logic.
- Used the `ApiController` attribute for automatic request validation.
- Implemented centralized exception handling using ASP.NET Core's `IExceptionHandler`.
- Used ProblemDetails to provide standardized API error responses.
- Added structured logging for unexpected application errors.
- Mapped invalid requests to HTTP 400, provider failures to appropriate HTTP 502, 503, and 504 responses, and unexpected errors to HTTP 500.
- Added separate liveness and readiness health checks.

