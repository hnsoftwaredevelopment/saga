using EbookManager.Domain.Authors;

namespace EbookManager.Infrastructure.Persistence.Entities;

public sealed class AuthorAliasEntity
{
    public Guid Id { get; set; }
    public Guid OwnerId { get; set; }
    public AuthorEntity Owner { get; set; } = null!;
    public Guid? LinkedId { get; set; }
    public AuthorEntity? Linked { get; set; }
    public string? Name { get; set; }
    public string? NormalizedName { get; set; }
    public AuthorAliasKind Kind { get; set; }
}
