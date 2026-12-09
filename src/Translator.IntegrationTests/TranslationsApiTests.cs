using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net;
using System.Net.Http.Json;
using Translator.Api.Data;
using Translator.Api.Exceptions;
using Translator.Api.Models;
using Translator.Api.Providers;

namespace Translator.IntegrationTests
{
    public class TranslationsApiTests
    {
        [Fact]
        public async Task PostTranslations_ValidRequest_ReturnsTranslatedResponse()
        {
            var databasePath = Path.Combine(Path.GetTempPath(), $"translator-{Guid.NewGuid():N}.db");

            await using var factory = new WebApplicationFactory<Program>()
                .WithWebHostBuilder(builder =>
                {
                    builder.ConfigureServices(services =>
                    {
                        services.RemoveAll<DbContextOptions<TranslationDbContext>>();
                        services.RemoveAll<TranslationDbContext>();
                        services.AddDbContext<TranslationDbContext>(options =>
                            options.UseSqlite($"Data Source={databasePath}"));
                    });
                });

            using (var scope = factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<TranslationDbContext>();
                await dbContext.Database.EnsureCreatedAsync();
            }

            var client = factory.CreateClient();
            var response = await client.PostAsJsonAsync("/api/translations", new CreateTranslationRequest
            {
                Text = "Hello",
                TargetLanguage = "fr"
            });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var translation = await response.Content.ReadFromJsonAsync<TranslationResponse>();
            Assert.NotNull(translation);
            Assert.NotEqual(Guid.Empty, translation.Id);
            Assert.Equal("Hello", translation.OriginalText);
            Assert.Equal("French translation: Hello", translation.TranslatedText);
            Assert.Equal("fr", translation.TargetLanguage);

            // Get translation history
            var historyResponse = await client.GetAsync("/api/translations");

            Assert.Equal(HttpStatusCode.OK, historyResponse.StatusCode);

            var history = await historyResponse.Content
                .ReadFromJsonAsync<TranslationHistoryResponse>();

            Assert.NotNull(history);
            Assert.Equal(1, history.TotalCount);

            var savedTranslation = Assert.Single(history.Translations);

            Assert.Equal(translation.Id, savedTranslation.Id);
            Assert.Equal("Hello", savedTranslation.OriginalText);
            Assert.Equal("French translation: Hello", savedTranslation.TranslatedText);
        }

        [Fact]
        public async Task PostTranslations_EmptyText_ReturnsBadRequest()
        {
            await using var factory = new WebApplicationFactory<Program>();
            var client = factory.CreateClient();

            var response = await client.PostAsJsonAsync(
                "/api/translations",
                new CreateTranslationRequest
                {
                    Text = "",
                    TargetLanguage = "fr"
                });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task PostTranslations_UnsupportedLanguage_ReturnsBadRequest()
        {
            await using var factory = new WebApplicationFactory<Program>();
            var client = factory.CreateClient();

            var response = await client.PostAsJsonAsync(
                "/api/translations",
                new CreateTranslationRequest
                {
                    Text = "Hello",
                    TargetLanguage = "de"
                });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task PostTranslations_ProviderUnavailable_ReturnsServiceUnavailable()
        {
            var databasePath = Path.Combine(Path.GetTempPath(), $"translator-{Guid.NewGuid():N}.db");

            await using var factory = new WebApplicationFactory<Program>()
                .WithWebHostBuilder(builder =>
                {
                    builder.ConfigureServices(services =>
                    {
                        services.RemoveAll<DbContextOptions<TranslationDbContext>>();
                        services.RemoveAll<TranslationDbContext>();
                        services.AddDbContext<TranslationDbContext>(options =>
                            options.UseSqlite($"Data Source={databasePath}"));

                        services.RemoveAll<ITranslationProvider>();

                        services.AddScoped<ITranslationProvider>(_ =>
                            new FailingTranslationProvider());
                    });
                });

            using (var scope = factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<TranslationDbContext>();
                await dbContext.Database.EnsureCreatedAsync();
            }

            var client = factory.CreateClient();

            var response = await client.PostAsJsonAsync(
                "/api/translations",
                new CreateTranslationRequest
                {
                    Text = "Hello",
                    TargetLanguage = "fr"
                });

            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        }

        [Fact]
        public async Task GetTranslations_MultipleRecords_ReturnsAllTranslations()
        {
            var databasePath = Path.Combine(Path.GetTempPath(), $"translator-{Guid.NewGuid():N}.db");

            await using var factory = new WebApplicationFactory<Program>()
                .WithWebHostBuilder(builder =>
                {
                    builder.ConfigureServices(services =>
                    {
                        services.RemoveAll<DbContextOptions<TranslationDbContext>>();
                        services.RemoveAll<TranslationDbContext>();

                        services.AddDbContext<TranslationDbContext>(options =>
                            options.UseSqlite($"Data Source={databasePath}"));
                    });
                });

            using (var scope = factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider
                    .GetRequiredService<TranslationDbContext>();

                await dbContext.Database.EnsureCreatedAsync();
            }

            var client = factory.CreateClient();

            // First translation
            var firstResponse = await client.PostAsJsonAsync(
                "/api/translations",
                new CreateTranslationRequest
                {
                    Text = "Hello",
                    TargetLanguage = "fr"
                });

            Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

            var firstTranslation = await firstResponse.Content
                .ReadFromJsonAsync<TranslationResponse>();

            Assert.NotNull(firstTranslation);

            // Second translation
            var secondResponse = await client.PostAsJsonAsync(
                "/api/translations",
                new CreateTranslationRequest
                {
                    Text = "Good morning",
                    TargetLanguage = "fr"
                });

            Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);

            var secondTranslation = await secondResponse.Content
                .ReadFromJsonAsync<TranslationResponse>();

            Assert.NotNull(secondTranslation);

            // Retrieve translation history
            var historyResponse = await client.GetAsync("/api/translations");

            Assert.Equal(HttpStatusCode.OK, historyResponse.StatusCode);

            var history = await historyResponse.Content
                .ReadFromJsonAsync<TranslationHistoryResponse>();

            Assert.NotNull(history);
            Assert.Equal(2, history.TotalCount);
            Assert.Equal(2, history.Translations.Count);

            Assert.Contains(history.Translations, x =>
                x.Id == firstTranslation.Id &&
                x.OriginalText == "Hello");

            Assert.Contains(history.Translations, x =>
                x.Id == secondTranslation.Id &&
                x.OriginalText == "Good morning");
        }

        [Fact]
        public async Task PostTranslations_EmptyProviderResponse_ReturnsBadGateway()
        {
            var databasePath = Path.Combine(Path.GetTempPath(), $"translator-{Guid.NewGuid():N}.db");

            await using var factory = new WebApplicationFactory<Program>()
                .WithWebHostBuilder(builder =>
                {
                    builder.ConfigureServices(services =>
                    {
                        services.RemoveAll<DbContextOptions<TranslationDbContext>>();
                        services.RemoveAll<TranslationDbContext>();

                        services.AddDbContext<TranslationDbContext>(options =>
                            options.UseSqlite($"Data Source={databasePath}"));

                        services.RemoveAll<ITranslationProvider>();

                        services.AddScoped<ITranslationProvider>(_ =>
                            new EmptyResponseTranslationProvider());
                    });
                });

            using (var scope = factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider
                    .GetRequiredService<TranslationDbContext>();

                await dbContext.Database.EnsureCreatedAsync();
            }

            var client = factory.CreateClient();

            var response = await client.PostAsJsonAsync(
                "/api/translations",
                new CreateTranslationRequest
                {
                    Text = "Hello",
                    TargetLanguage = "fr"
                });

            Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);

            using (var scope = factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider
                    .GetRequiredService<TranslationDbContext>();

                //var savedRecords = await dbContext.TranslationRecords.CountAsync();
                var savedRecords = await dbContext.Translations.CountAsync();

                Assert.Equal(0, savedRecords);
            }
        }

    }
    public class EmptyResponseTranslationProvider : ITranslationProvider
    {
        public Task<string> TranslateAsync(
            string text,
            string targetLanguage,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(string.Empty);
        }
    }
    public class FailingTranslationProvider : ITranslationProvider
    {
        public Task<string> TranslateAsync(
            string text,
            string targetLanguage,
            CancellationToken cancellationToken)
        {
            throw new TranslationProviderUnavailableException(
                "The translation provider is unavailable.");
        }
    }
}
