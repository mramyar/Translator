namespace Translator.Api.Models
{
    public class TranslationHistoryResponse
    {
        public IReadOnlyCollection<TranslationResponse> Translations { get; set; } = new List<TranslationResponse>();

        public int TotalCount { get; set; }
    }
}
