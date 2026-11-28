using EbookManager.Domain.Authors;

namespace EbookManager.Domain.Abstractions;

public interface IAuthorExclusionRepository
{
    Task<IReadOnlyList<AuthorExclusionPair>> LoadExclusionsAsync(CancellationToken token);
    Task<bool> ExcludeAsync(AuthorExclusionPair pair, CancellationToken token);
    Task RestoreAsync(AuthorExclusionPair pair, CancellationToken token);
}
