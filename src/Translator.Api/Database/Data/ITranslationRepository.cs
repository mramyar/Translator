using Translator.Api.Entities;

namespace Translator.Api.Database.Data
{
    public interface ITranslationRepository
    {
        Task AddAsync(TranslationRecord translation, CancellationToken cancellationToken);
        Task<IReadOnlyCollection<TranslationRecord>> GetAllAsync(CancellationToken cancellationToken);

    }
}
