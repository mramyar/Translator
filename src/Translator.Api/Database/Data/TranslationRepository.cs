using Microsoft.EntityFrameworkCore;
using Translator.Api.Database.Data;
using Translator.Api.Entities;

namespace Translator.Api.Data;

public class TranslationRepository : ITranslationRepository
{
    private readonly TranslationDbContext _context;

    public TranslationRepository(TranslationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(TranslationRecord translation, CancellationToken cancellationToken)
    {
        await _context.Translations.AddAsync(translation, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<TranslationRecord>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _context.Translations
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }
}