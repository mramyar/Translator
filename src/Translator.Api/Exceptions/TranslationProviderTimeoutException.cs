
namespace Translator.Api.Exceptions;

public class TranslationProviderTimeoutException : TranslationProviderException
{
    public TranslationProviderTimeoutException(string message)
        : base(message)
    {
    }

    public TranslationProviderTimeoutException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}