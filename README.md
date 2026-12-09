# Translator API

A RESTful ASP.NET Core Web API that translates English text into French, stores translation records, and provides access to translation history.

## Features

- Translate English text into French.
- Store every successful translation in a database.
- Retrieve translation history.
- Support interchangeable translation providers through dependency injection.
- Fake translation provider for local development without external API credentials.
- Optional Azure AI Translator integration.
- Support SQLite for local development and SQL Server through configurable database provider selection.
- Input validation and standardized error responses using ProblemDetails.
- Configurable HTTP timeouts and resilience policies.
- Health-check endpoints for application liveness and database readiness.
- Unit and integration tests.

## Technology Stack

- C# / .NET 10
- ASP.NET Core Web API
- Entity Framework Core
- SQLite / SQL Server
- HttpClientFactory
- Polly / Microsoft.Extensions.Http.Resilience
- xUnit
- Moq
- WebApplicationFactory

## Architecture

The application follows a layered architecture:

- **Controllers:** Handle HTTP requests and responses.
- **Services:** Contain translation business logic and validation.
- **Providers:** Implement translation providers, including Fake and Azure.
- **Data:** Handle database access through Entity Framework Core.
- **Entities:** Represent database records.
- **Models:** Define API request and response objects.
- **Exceptions:** Define custom exceptions for translation provider failures.

The translation provider and persistence layers are abstracted behind interfaces, making them easier to replace and test independently.

## Configuration

Application settings are configured in `appsettings.json`.

Example:

```json
{
  "Database": {
    "Provider": "SQLite"
  },
  "Translation": {
    "Provider": "Fake",
    "SourceLanguage": "en",
    "SupportedTargetLanguages": ["fr"],
    "ProviderTimeoutSeconds": 10,
    "MaxRetryAttempts": 2
  },
  "ConnectionStrings": {
    "TranslationDatabase": "Data Source=Database/translations.db"
  },
  "AzureTranslator": {
    "Endpoint": "",
    "Key": "",
    "Region": ""
  }
}
```

### Database Configuration

The database provider can be selected through the `Database:Provider` setting.

- `SQLite`: Used for local development.
- `SqlServer`: Selects the SQL Server Entity Framework Core provider.

The repository and DbContext use Entity Framework Core abstractions, allowing the database provider to be selected through configuration.

Note: The current EF Core migration was generated for SQLite. A separate SQL Server migration set is required before using SQL Server with a production database.

### Fake Provider

The Fake provider is enabled by default. It simulates a French translation and allows the application to run locally without an external API key.

Note: The Fake provider does not perform actual language translation.

### Azure AI Translator

To use Azure AI Translator:

1. Create an Azure Translator resource.
2. Obtain the endpoint, subscription key, and region.
3. Configure the `AzureTranslator` settings.
4. Change `Translation:Provider` to `Azure`.

## Running the Application

### Prerequisites

- .NET 10 SDK
- Visual Studio 2026 or another compatible .NET IDE

### Run locally

1. Clone the repository.
2. Open the solution in Visual Studio.
3. Ensure `Database:Provider` is set to `SQLite`.
4. Configure the database connection string.
5. From the solution directory, apply the existing EF Core migration:

```bash
dotnet ef database update --project Translator.Api --startup-project Translator.Api
```

6. Run the `Translator.Api` project.

The API is available locally at the configured application URL.

The API listens on http://localhost:5168. Try it with `Translator.Api.http`.

Swagger UI and the OpenAPI document are enabled in the Development environment.

A SQLite file (`translations.db`) is created in the working directory on first run.

## API Endpoints

### Translate text

`POST /api/Translations`

Request:

```json
{
  "text": "Hello, how are you?",
  "targetLanguage": "fr"
}
```

Returns the translation and its record details.
```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "originalText": "string",
  "translatedText": "string",
  "sourceLanguage": "string",
  "targetLanguage": "string",
  "createdAtUtc": "2026-11-27T01:24:34.434Z"
}
```

### Get translation history

`GET /api/Translations`

Returns previously stored translations, ordered by creation date (newest first).

Note: Pagination is not currently implemented. It would be a valuable enhancement for handling large translation histories efficiently.

### Health Checks

| Endpoint | Description |
|---|---|
| `GET /health` | Checks whether the application is running. |
| `GET /health/ready` | Checks whether the application can connect to its database. |

The readiness endpoint returns an unhealthy status if the database check fails.

## Error Handling

The API uses centralized exception handling and standardized ProblemDetails responses.

| HTTP Status | Description |
|---|---|
| 400 | Invalid request or unsupported language |
| 502 | Translation provider returned an invalid response or failed unexpectedly |
| 503 | Translation provider is unavailable |
| 504 | Translation provider timed out |
| 500 | Unexpected internal server error |

## Resilience

The Azure HTTP client uses configurable timeout and resilience policies.

- Configurable request timeout.
- Retry policies for eligible transient failures.
- Exponential backoff and jitter.
- Automatic retries are disabled for unsafe HTTP methods, including POST, to avoid unintentionally repeating translation requests.

## Running Tests

Run all tests from the solution directory.

The solution includes:

- **Unit tests:** Test translation service behavior and Azure provider responses and failures.
- **Integration tests:** Test API endpoints, request validation, error handling, and database persistence using an isolated SQLite database.

## Future Improvements

- Support additional source and target languages.
- Add pagination and filtering to translation history.
- Add authentication and authorization.
- Complete SQL Server migration support.
- Deploy the application to Azure.
- Add CI/CD automation.
