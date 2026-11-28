namespace EbookManager.Domain.Authors;

public readonly record struct AuthorExclusionPair
{
    private AuthorExclusionPair(Guid firstId, Guid secondId) => (FirstId, SecondId) = (firstId, secondId);
    public Guid FirstId { get; }
    public Guid SecondId { get; }
    public bool IsValid => FirstId != Guid.Empty && SecondId != Guid.Empty && FirstId != SecondId;

    public static AuthorExclusionPair Create(Guid firstId, Guid secondId) => firstId.CompareTo(secondId) <= 0
        ? new(firstId, secondId) : new(secondId, firstId);
}
