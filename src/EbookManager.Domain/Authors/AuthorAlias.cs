namespace EbookManager.Domain.Authors;

public enum AuthorAliasKind { Alias, Pseudonym, Spelling }

public sealed record AuthorAlias(Guid Id, Guid OwnerId, string OwnerName, Guid? LinkedId, string Name,
    AuthorAliasKind Kind, int OwnerBooks, int LinkedBooks);

public sealed record AuthorAliasChange(Guid OwnerId, string OwnerName, Guid? LinkedId, string Name,
    AuthorAliasKind Kind, AuthorAlias? Original = null, bool Remove = false);

public enum AliasResult { Saved, Invalid, ExistingName, AlreadyLinked, Excluded, Conflict }
