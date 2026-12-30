using EbookManager.Domain.Authors;

namespace EbookManager.Domain.Abstractions;

public interface IAuthorAliasRepository
{
    Task<AuthorPage> SearchAliasCandidatesAsync(string query, int skip, int take, CancellationToken token);
    Task<IReadOnlyList<AuthorAlias>> GetAliasesAsync(Guid authorId, CancellationToken token);
    Task<AliasResult> ChangeAliasAsync(AuthorAliasChange change, CancellationToken token);
}
