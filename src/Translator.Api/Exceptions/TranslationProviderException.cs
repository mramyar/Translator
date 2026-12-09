
namespace Translator.Api.Exceptions;

public class TranslationProviderException : Exception
{
    public TranslationProviderException(string message)
        : base(message)
    {
    }

    public TranslationProviderException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}