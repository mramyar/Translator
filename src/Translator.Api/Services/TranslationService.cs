using Microsoft.Extensions.Options;
using Translator.Api.Configuration;
using Translator.Api.Entities;
using Translator.Api.Models;
using Translator.Api.Exceptions;
using Translator.Api.Database.Data;
using Translator.Api.Providers;

namespace Translator.Api.Services;

public class TranslationService : ITranslationService
{
    private readonly ITranslationProvider _translationProvider;
    private readonly ITranslationRepository _translationRepository;
    private readonly TranslationOptions _options;

    public TranslationService(ITranslationProvider translationProvider, ITranslationRepository translationRepository, IOptions<TranslationOptions> options)
    {
        _translationProvider = translationProvider;
        _translationRepository = translationRepository;
        _options = options.Value;
    }

    public async Task<TranslationResponse> TranslateAsync(CreateTranslationRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Text))
        {
            throw new ArgumentException("Text cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(request.TargetLanguage))
        {
            throw new ArgumentException("Target language is required.");
        }

        var targetLanguage = request.TargetLanguage.Trim().ToLowerInvariant();

        var isSupported = _options.SupportedTargetLanguages.Contains(targetLanguage, StringComparer.OrdinalIgnoreCase);

        if (!isSupported)
        {
            throw new NotSupportedException($"The target language '{targetLanguage}' is not supported.");
        }

        var originalText = request.Text.Trim();

        var translatedText = await _translationProvider.TranslateAsync(originalText, targetLanguage, cancellationToken);

        if (string.IsNullOrWhiteSpace(translatedText))
        {
            throw new TranslationProviderException("The translation provider returned an empty response.");
        }

        var record = new TranslationRecord
        {
            Id = Guid.NewGuid(),
            OriginalText = originalText,
            TranslatedText = translatedText,
            SourceLanguage = _options.SourceLanguage,
            TargetLanguage = targetLanguage,
            CreatedAtUtc = DateTime.UtcNow
        };

        await _translationRepository.AddAsync(record, cancellationToken);

        return new TranslationResponse
        {
            Id = record.Id,
            OriginalText = record.OriginalText,
            TranslatedText = record.TranslatedText,
            SourceLanguage = record.SourceLanguage,
            TargetLanguage = record.TargetLanguage,
            CreatedAtUtc = record.CreatedAtUtc
        };
    }

    public async Task<TranslationHistoryResponse> GetHistoryAsync(CancellationToken cancellationToken)
    {
        var records = await _translationRepository.GetAllAsync(cancellationToken);

        var translations = records
            .Select(record => new TranslationResponse
            {
                Id = record.Id,
                OriginalText = record.OriginalText,
                TranslatedText = record.TranslatedText,
                SourceLanguage = record.SourceLanguage,
                TargetLanguage = record.TargetLanguage,
                CreatedAtUtc = record.CreatedAtUtc
            })
            .ToList();

        return new TranslationHistoryResponse
        {
            Translations = translations,
            TotalCount = translations.Count
        };
    }
}