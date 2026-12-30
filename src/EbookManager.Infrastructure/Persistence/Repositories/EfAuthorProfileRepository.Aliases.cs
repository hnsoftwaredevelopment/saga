using EbookManager.Application.Metadata;
using EbookManager.Domain.Authors;
using EbookManager.Infrastructure.Persistence.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EbookManager.Infrastructure.Persistence.Repositories;

public sealed partial class EfAuthorProfileRepository
{
    public async Task<IReadOnlyList<AuthorAlias>> GetAliasesAsync(Guid authorId, CancellationToken token)
    {
        await using var db = factory.Create(libraryPath);
        return await db.AuthorAliases.AsNoTracking()
            .Where(a => a.OwnerId == authorId || a.LinkedId == authorId)
            .OrderBy(a => a.Linked == null ? a.NormalizedName : a.Linked.NormalizedName)
            .Select(a => new AuthorAlias(a.Id, a.OwnerId, a.Owner.Name, a.LinkedId,
                a.Linked == null ? a.Name! : a.Linked.Name, a.Kind,
                a.Owner.BookAuthors.Count, a.Linked == null ? 0 : a.Linked.BookAuthors.Count))
            .ToArrayAsync(token);
    }

    public async Task<AliasResult> ChangeAliasAsync(AuthorAliasChange change, CancellationToken token)
    {
        if (change.OwnerId == Guid.Empty || change.OwnerId == change.LinkedId ||
            !Enum.IsDefined(change.Kind) || !MetadataQualityAuthorRules.IsUsable(change.Name) ||
            !MetadataQualityAuthorRules.IsUsable(change.OwnerName)) return AliasResult.Invalid;

        await using var db = factory.Create(libraryPath);
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        if (!await db.Authors.AnyAsync(x => x.Id == change.OwnerId && x.Name == change.OwnerName, token))
            return AliasResult.Conflict;

        AuthorAliasEntity row;
        if (change.Original is { } original)
        {
            var current = await db.AuthorAliases.Include(a => a.Linked).SingleOrDefaultAsync(a => a.Id == original.Id, token);
            if (current is null || current.OwnerId != original.OwnerId || current.OwnerId != change.OwnerId ||
                current.LinkedId != original.LinkedId || current.Kind != original.Kind ||
                (current.Linked?.Name ?? current.Name) != original.Name) return AliasResult.Conflict;
            row = current;
            if (change.Remove)
            {
                db.AuthorAliases.Remove(row);
                await db.SaveChangesAsync(token);
                await transaction.CommitAsync(token);
                return AliasResult.Saved;
            }
            // Editing an existing link can only change its type. Reassignment requires unlinking first.
            if (row.LinkedId != change.LinkedId) return AliasResult.Invalid;
        }
        else
        {
            if (change.Remove) return AliasResult.Invalid;
            row = new() { Id = Guid.NewGuid(), OwnerId = change.OwnerId, LinkedId = change.LinkedId };
            db.AuthorAliases.Add(row);
        }

        if (await db.AuthorAliases.AnyAsync(a => a.LinkedId == change.OwnerId, token))
            return AliasResult.AlreadyLinked;
        row.Kind = change.Kind;
        var name = change.Name.Trim();
        var normalized = name.ToLowerInvariant();
        if (change.LinkedId is Guid linked)
        {
            if (!await db.Authors.AnyAsync(x => x.Id == linked && x.Name == change.Name, token))
                return AliasResult.Conflict;
            if (await db.AuthorAliases.AnyAsync(a => a.Id != row.Id &&
                (a.LinkedId == linked || a.OwnerId == linked || a.NormalizedName == normalized), token))
                return AliasResult.AlreadyLinked;

            // An exclusion between two pseudonyms also contradicts membership of the same group.
            var group = db.AuthorAliases.Where(a => a.OwnerId == change.OwnerId && a.LinkedId != null)
                .Select(a => a.LinkedId!.Value);
            if (await db.AuthorExclusions.AnyAsync(e =>
                (e.FirstAuthorId == linked && (e.SecondAuthorId == change.OwnerId || group.Contains(e.SecondAuthorId))) ||
                (e.SecondAuthorId == linked && (e.FirstAuthorId == change.OwnerId || group.Contains(e.FirstAuthorId))), token))
                return AliasResult.Excluded;
        }
        else
        {
            if (name.Length > 256 || name.Any(char.IsControl)) return AliasResult.Invalid;
            // A later import can introduce a matching author. Allow type edits without linking it.
            if (row.NormalizedName != normalized && await db.Authors.AnyAsync(x => x.NormalizedName == normalized, token))
                return AliasResult.ExistingName;
            if (await db.AuthorAliases.AnyAsync(a => a.Id != row.Id && a.NormalizedName == normalized, token))
                return AliasResult.AlreadyLinked;
            row.Name = name;
            row.NormalizedName = normalized;
        }

        try
        {
            await db.SaveChangesAsync(token);
            await transaction.CommitAsync(token);
            return AliasResult.Saved;
        }
        catch (DbUpdateException e) when (e.InnerException is SqliteException { SqliteErrorCode: 19 })
        {
            return AliasResult.Conflict;
        }
    }
}
