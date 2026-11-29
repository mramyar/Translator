
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using Polly.Timeout;
using Translator.Api.Configuration;
using Translator.Api.Exceptions;

namespace Translator.Api.Providers;

public class AzureTranslationProvider : ITranslationProvider
{
    private readonly HttpClient _httpClient;
    private readonly AzureTranslatorOptions _azureOptions;
    private readonly TranslationOptions _translationOptions;

    public AzureTranslationProvider(
        HttpClient httpClient,
        IOptions<AzureTranslatorOptions> azureOptions,
        IOptions<TranslationOptions> translationOptions)
    {
        _httpClient = httpClient;
        _azureOptions = azureOptions.Value;
        _translationOptions = translationOptions.Value;
    }

    public async Task<string> TranslateAsync(
        string text,
        string targetLanguage,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_azureOptions.Endpoint) ||
            string.IsNullOrWhiteSpace(_azureOptions.Key))
        {
            throw new TranslationProviderException(
                "Azure Translator configuration is missing.");
        }

        var endpoint = _azureOptions.Endpoint.TrimEnd('/');

        var requestUri =
            $"{endpoint}/translate?api-version=3.0" +
            $"&from={Uri.EscapeDataString(_translationOptions.SourceLanguage)}" +
            $"&to={Uri.EscapeDataString(targetLanguage)}";

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            requestUri);

        request.Headers.Add(
            "Ocp-Apim-Subscription-Key",
            _azureOptions.Key);

        if (!string.IsNullOrWhiteSpace(_azureOptions.Region))
        {
            request.Headers.Add(
                "Ocp-Apim-Subscription-Region",
                _azureOptions.Region);
        }

        request.Content = JsonContent.Create(
            new[] { new AzureTranslationRequest(text) });

        try
        {
            using var response = await _httpClient.SendAsync(
                request,
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.RequestTimeout)
            {
                throw new TranslationProviderTimeoutException(
                    "Azure Translator timed out.");
            }

            if (response.StatusCode == HttpStatusCode.TooManyRequests ||
                (int)response.StatusCode >= 500)
            {
                throw new TranslationProviderUnavailableException(
                    "Azure Translator is temporarily unavailable.");
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new TranslationProviderException(
                    "Azure Translator returned an unsuccessful response.");
            }

            var results =
                await response.Content.ReadFromJsonAsync<AzureTranslationResult[]>(
                    cancellationToken: cancellationToken);

            var translatedText = results?
                .FirstOrDefault()?
                .Translations?
                .FirstOrDefault()?
                .Text;

            if (string.IsNullOrWhiteSpace(translatedText))
            {
                throw new TranslationProviderException(
                    "Azure Translator returned an empty translation.");
            }

            return translatedText;
        }
        catch (TimeoutRejectedException ex)
        {
            throw new TranslationProviderTimeoutException(
                "Azure Translator took too long to respond.",
                ex);
        }
        catch (HttpRequestException ex)
        {
            throw new TranslationProviderUnavailableException(
                "Could not communicate with Azure Translator.",
                ex);
        }
        catch (JsonException ex)
        {
            throw new TranslationProviderException(
                "Azure Translator returned an invalid response.",
                ex);
        }
    }

    private sealed record AzureTranslationRequest(
        [property: JsonPropertyName("Text")] string Text);

    private sealed class AzureTranslationResult
    {
        [JsonPropertyName("translations")]
        public List<AzureTranslationItem>? Translations { get; set; }
    }

    private sealed class AzureTranslationItem
    {
        [JsonPropertyName("text")]
        public string? Text { get; set; }
    }
}
