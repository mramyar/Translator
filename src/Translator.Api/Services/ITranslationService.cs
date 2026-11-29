using Translator.Api.Models;

namespace Translator.Api.Services
{
    public interface ITranslationService
    {
        Task<TranslationResponse> TranslateAsync(CreateTranslationRequest request, CancellationToken cancellationToken);
        Task<TranslationHistoryResponse> GetHistoryAsync(CancellationToken cancellationToken);

    }
}
