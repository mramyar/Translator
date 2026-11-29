namespace Translator.Api.Configuration
{
    public class TranslationOptions
    {
        public const string SectionName = "Translation";
        public string Provider { get; set; } = "Fake";
        public string SourceLanguage { get; set; } = "en";
        public string[] SupportedTargetLanguages { get; set; } = ["fr"];
        public int ProviderTimeoutSeconds { get; set; } = 10;
        public int MaxRetryAttempts { get; set; } = 2;
    }
}
