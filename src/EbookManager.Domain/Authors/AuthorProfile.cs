namespace EbookManager.Domain.Authors;

public sealed record AuthorProfile(Guid Id, string Name, string? Biography, string? WebsiteUrl, string? PhotoRelativePath);
public sealed record AuthorSummary(Guid Id, string Name, int BookCount)
{
    public string? MatchedAlias { get; init; }
}
public sealed record AuthorBook(Guid Id, string Title, string? Series)
{
    public string Authors { get; init; } = "";
}
public sealed record AuthorBookPage(IReadOnlyList<AuthorBook> Books, int TotalCount);
public sealed record AuthorPage(IReadOnlyList<AuthorSummary> Authors, int TotalCount);
public enum AuthorProfileSaveStatus { Saved, Conflict }
