
namespace Translator.Api.Exceptions;

public class TranslationProviderUnavailableException : TranslationProviderException
{
    public TranslationProviderUnavailableException(string message)
        : base(message)
    {
    }

    public TranslationProviderUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}