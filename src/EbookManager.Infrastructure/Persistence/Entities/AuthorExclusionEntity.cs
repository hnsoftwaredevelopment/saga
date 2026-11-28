namespace EbookManager.Infrastructure.Persistence.Entities;

public sealed class AuthorExclusionEntity
{
    public Guid FirstAuthorId { get; set; }
    public Guid SecondAuthorId { get; set; }
}
