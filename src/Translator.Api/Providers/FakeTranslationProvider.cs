namespace Translator.Api.Providers
{
    public class FakeTranslationProvider : ITranslationProvider
    {
        public Task<string> TranslateAsync(string text, string targetLanguage, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (targetLanguage.Equals("fr", StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult($"French translation: {text}");
            }
            throw new NotImplementedException($"The language '{targetLanguage}' is not supported.");
        }
    }

}
