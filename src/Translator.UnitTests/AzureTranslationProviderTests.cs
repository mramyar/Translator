using Microsoft.Extensions.Options;
using Translator.Api.Configuration;
using Translator.Api.Exceptions;
using Translator.Api.Providers;
using System.Net;

namespace Translator.UnitTests
{
    public class AzureTranslationProviderTests
    {
        [Fact]
        public async Task TranslateAsync_WhenAzureReturns503_ThrowsUnavailableException()
        {
            // Arrange
            var handler = new FakeHttpMessageHandler(
                HttpStatusCode.ServiceUnavailable);

            var httpClient = new HttpClient(handler);

            var azureOptions = Options.Create(new AzureTranslatorOptions
            {
                Endpoint = "https://test.example.com",
                Key = "test-key"
            });

            var translationOptions = Options.Create(new TranslationOptions
            {
                SourceLanguage = "en"
            });

            var provider = new AzureTranslationProvider(
                httpClient,
                azureOptions,
                translationOptions);

            await Assert.ThrowsAsync<TranslationProviderUnavailableException>(
                () => provider.TranslateAsync("Hello", "fr", CancellationToken.None));
        }

        [Fact]
        public async Task TranslateAsync_WhenAzureReturnsInvalidJson_ThrowsProviderException()
        {
            // Arrange
            var handler = new FakeHttpMessageHandler(
                HttpStatusCode.OK,
                "This is not valid JSON");

            var httpClient = new HttpClient(handler);

            var azureOptions = Options.Create(new AzureTranslatorOptions
            {
                Endpoint = "https://test.example.com",
                Key = "test-key"
            });

            var translationOptions = Options.Create(new TranslationOptions
            {
                SourceLanguage = "en"
            });

            var provider = new AzureTranslationProvider(
                httpClient,
                azureOptions,
                translationOptions);

            // Act & Assert
            await Assert.ThrowsAsync<TranslationProviderException>(
                () => provider.TranslateAsync("Hello", "fr", CancellationToken.None));
        }

        [Fact]
        public async Task TranslateAsync_WhenRequestTimesOut_ThrowsTimeoutException()
        {
            var handler = new FakeTimeoutHttpMessageHandler();
            var httpClient = new HttpClient(handler);

            var azureOptions = Options.Create(new AzureTranslatorOptions
            {
                Endpoint = "https://test.example.com",
                Key = "test-key"
            });

            var translationOptions = Options.Create(new TranslationOptions
            {
                SourceLanguage = "en"
            });

            var provider = new AzureTranslationProvider(
                httpClient,
                azureOptions,
                translationOptions);

            await Assert.ThrowsAsync<TranslationProviderTimeoutException>(
                () => provider.TranslateAsync("Hello", "fr", CancellationToken.None));
        }

        [Fact]
        public async Task TranslateAsync_WhenAzureReturnsValidResponse_ReturnsTranslatedText()
        {
            // Arrange
            var responseJson = """
        [
            {
                "translations": [
                    {
                        "text": "Bonjour",
                        "to": "fr"
                    }
                ]
            }
        ]
        """;

            var handler = new FakeHttpMessageHandler(
                HttpStatusCode.OK,
                responseJson);

            var httpClient = new HttpClient(handler);

            var azureOptions = Options.Create(new AzureTranslatorOptions
            {
                Endpoint = "https://test.example.com",
                Key = "test-key"
            });

            var translationOptions = Options.Create(new TranslationOptions
            {
                SourceLanguage = "en"
            });

            var provider = new AzureTranslationProvider(
                httpClient,
                azureOptions,
                translationOptions);

            // Act
            var result = await provider.TranslateAsync(
                "Hello",
                "fr",
                CancellationToken.None);

            // Assert
            Assert.Equal("Bonjour", result);
        }

    }

    public class FakeHttpMessageHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _statusCode;
        private readonly string? _responseBody;

        public FakeHttpMessageHandler(
            HttpStatusCode statusCode,
            string? responseBody = null)
        {
            _statusCode = statusCode;
            _responseBody = responseBody;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var response = new HttpResponseMessage(_statusCode);

            if (_responseBody != null)
            {
                response.Content = new StringContent(
                    _responseBody,
                    System.Text.Encoding.UTF8,
                    "application/json");
            }

            return Task.FromResult(response);
        }
    }
    public class FakeTimeoutHttpMessageHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            throw new Polly.Timeout.TimeoutRejectedException();
        }
    }

}
