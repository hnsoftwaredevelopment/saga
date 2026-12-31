using EbookManager.Application.Authors;
using EbookManager.Domain.Abstractions;
using EbookManager.Domain.Authors;
using EbookManager.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace EbookManager.Infrastructure.Persistence.Repositories;

public sealed partial class EfAuthorProfileRepository(LibraryDbContextFactory factory, string libraryPath) : IAuthorProfileRepository, IAuthorRenameRepository, IAuthorMergeRepository, IAuthorExclusionRepository, IAuthorAliasRepository
{
    public Task<AuthorPage> SearchAsync(string query, int skip, int take, CancellationToken cancellationToken) =>
        SearchAuthorsAsync(query, skip, take, true, cancellationToken);

    public Task<AuthorPage> SearchAliasCandidatesAsync(string query, int skip, int take, CancellationToken cancellationToken) =>
        SearchAuthorsAsync(query, skip, take, false, cancellationToken);

    private async Task<AuthorPage> SearchAuthorsAsync(string query, int skip, int take, bool includeAliases, CancellationToken cancellationToken)
    {
        ValidatePage(skip, take);
        await using var context = factory.Create(libraryPath);
        var authors = context.Authors.AsNoTracking().Where(x =>
            x.NormalizedName != "unknown" && x.Name.Trim() != "" &&
            (x.BookAuthors.Any() || x.Biography != null || x.WebsiteUrl != null || x.PhotoRelativePath != null ||
             context.AuthorAliases.Any(a => a.OwnerId == x.Id || a.LinkedId == x.Id)));
        var normalized = query.Trim().ToLowerInvariant();
        if (normalized.Length > 0)
        {
            authors = authors.Where(x => x.NormalizedName.Contains(normalized) || includeAliases &&
                context.AuthorAliases.Any(a => a.OwnerId == x.Id &&
                    (a.Linked == null ? a.NormalizedName! : a.Linked.NormalizedName).Contains(normalized)));
        }
        var count = await authors.CountAsync(cancellationToken);
        var page = await authors.OrderByDescending(x => x.NormalizedName == normalized)
            .ThenBy(x => x.NormalizedName).ThenBy(x => x.Id)
            .Skip(skip).Take(take)
            .Select(x => new AuthorSummary(x.Id, x.Name, x.BookAuthors.Count)
            {
                MatchedAlias = normalized == "" || x.NormalizedName.Contains(normalized) ? null :
                    context.AuthorAliases.Where(a => a.OwnerId == x.Id &&
                        (a.Linked == null ? a.NormalizedName! : a.Linked.NormalizedName).Contains(normalized))
                        .OrderBy(a => a.Id).Select(a => a.Linked == null ? a.Name : a.Linked.Name).FirstOrDefault()
            })
            .ToListAsync(cancellationToken);
        return new AuthorPage(page, count);
    }

    public async Task<AuthorProfile?> GetAsync(Guid authorId, CancellationToken cancellationToken)
    {
        await using var context = factory.Create(libraryPath);
        return await context.Authors.AsNoTracking().Where(x => x.Id == authorId)
            .Select(x => new AuthorProfile(x.Id, x.Name, x.Biography, x.WebsiteUrl, x.PhotoRelativePath))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<AuthorBookPage> ListBooksAsync(Guid authorId, bool includeLinked, int skip, int take,
        CancellationToken cancellationToken)
    {
        ValidatePage(skip, take);
        await using var context = factory.Create(libraryPath);
        var credits = context.BookAuthors.Where(a => a.AuthorId == authorId);
        if (includeLinked)
        {
            // Only explicit profile links participate. A matching standalone name is never a link.
            var owner = await context.AuthorAliases.Where(a => a.LinkedId == authorId)
                .Select(a => (Guid?)a.OwnerId).SingleOrDefaultAsync(cancellationToken) ?? authorId;
            var linked = context.AuthorAliases.Where(a => a.OwnerId == owner && a.LinkedId != null)
                .Select(a => a.LinkedId!.Value);
            credits = context.BookAuthors.Where(a => a.AuthorId == owner || linked.Contains(a.AuthorId));
        }

        // Page books, not credits: multiple matching names still produce just one row.
        var books = context.Books.AsNoTracking().Where(b => credits.Select(a => a.BookId).Contains(b.Id));
        var total = await books.CountAsync(cancellationToken);
        var rows = await books.OrderBy(b => b.NormalizedTitle).ThenBy(b => b.Id).Skip(skip).Take(take)
            .Select(b => new
            {
                b.Id, b.Title, b.Series,
                Names = b.BookAuthors.OrderBy(a => a.Order).Select(a => a.Author.Name).ToArray()
            }).ToListAsync(cancellationToken);
        return new(rows.Select(b => new AuthorBook(b.Id, b.Title, b.Series)
        {
            Authors = string.Join(", ", b.Names)
        }).ToArray(), total);
    }

    public async Task<AuthorProfileSaveStatus> SaveAsync(AuthorProfile original, AuthorProfile updated, CancellationToken cancellationToken)
    {
        if (original.Id == Guid.Empty || original.Id != updated.Id || original.Name != updated.Name)
        {
            throw new ArgumentException("Author identity cannot be changed by profile editing.");
        }
        AuthorProfileValidation.Validate(updated.Biography, updated.WebsiteUrl);
        await using var context = factory.Create(libraryPath);
        var affected = await context.Authors.Where(x => x.Id == original.Id && x.Name == original.Name &&
                x.Biography == original.Biography && x.WebsiteUrl == original.WebsiteUrl && x.PhotoRelativePath == original.PhotoRelativePath)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Biography, AuthorProfileValidation.NormalizeOptional(updated.Biography))
                .SetProperty(x => x.WebsiteUrl, AuthorProfileValidation.NormalizeOptional(updated.WebsiteUrl))
                .SetProperty(x => x.PhotoRelativePath, updated.PhotoRelativePath), cancellationToken);
        return affected == 1 ? AuthorProfileSaveStatus.Saved : AuthorProfileSaveStatus.Conflict;
    }

    private static void ValidatePage(int skip, int take)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(skip);
        if (take is < 1 or > 500) throw new ArgumentOutOfRangeException(nameof(take));
    }
}
