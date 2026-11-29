namespace Translator.Api.Entities
{
    public class TranslationRecord
    {
        public Guid Id { get; set; }
        public string OriginalText { get; set; } = string.Empty;
        public string TranslatedText { get; set; } = string.Empty;
        public string SourceLanguage { get; set; } = "en";
        public string TargetLanguage { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; }
    }
}
