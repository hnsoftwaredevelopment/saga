using EbookManager.Domain.Authors;
using Microsoft.EntityFrameworkCore;

namespace EbookManager.Infrastructure.Persistence.Repositories;

public sealed partial class EfAuthorProfileRepository
{
    public async Task<IReadOnlyList<AuthorExclusionPair>> LoadExclusionsAsync(CancellationToken token)
    {
        await using var context = factory.Create(libraryPath);
        var rows = await context.AuthorExclusions.AsNoTracking().ToArrayAsync(token);
        return rows.Select(row => AuthorExclusionPair.Create(row.FirstAuthorId, row.SecondAuthorId)).ToArray();
    }

    public async Task<bool> ExcludeAsync(AuthorExclusionPair pair, CancellationToken token)
    {
        if (!pair.IsValid) return false;
        await using var context = factory.Create(libraryPath);
        await using var transaction = await context.Database.BeginTransactionAsync(token);
        var owners = await context.AuthorAliases.Where(a => a.LinkedId == pair.FirstId || a.LinkedId == pair.SecondId)
            .ToDictionaryAsync(a => a.LinkedId!.Value, a => a.OwnerId, token);
        if (owners.GetValueOrDefault(pair.FirstId, pair.FirstId) == owners.GetValueOrDefault(pair.SecondId, pair.SecondId))
            return false;
        var inserted = await context.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT OR IGNORE INTO AuthorExclusions (FirstAuthorId, SecondAuthorId)
            SELECT {pair.FirstId}, {pair.SecondId}
            WHERE EXISTS (SELECT 1 FROM Authors WHERE Id = {pair.FirstId})
              AND EXISTS (SELECT 1 FROM Authors WHERE Id = {pair.SecondId})
            """, token);
        await transaction.CommitAsync(token);
        return inserted > 0 || await context.AuthorExclusions.AnyAsync(row => row.FirstAuthorId == pair.FirstId && row.SecondAuthorId == pair.SecondId, token);
    }

    public async Task RestoreAsync(AuthorExclusionPair pair, CancellationToken token)
    {
        await using var context = factory.Create(libraryPath);
        await context.AuthorExclusions.Where(row => row.FirstAuthorId == pair.FirstId && row.SecondAuthorId == pair.SecondId).ExecuteDeleteAsync(token);
    }
}
