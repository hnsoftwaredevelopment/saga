using EbookManager.Domain.Authors;
using EbookManager.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace EbookManager.Tests.Infrastructure;

public sealed partial class LibraryDbContextTests
{
    [Fact]
    public async Task Aliases_persist_in_one_library_without_moving_books_and_follow_explicit_renames()
    {
        using var library = new TemporaryLibrary();
        using var other = new TemporaryLibrary();
        var factory = await CreateMigratedFactoryAsync(library.DirectoryPath);
        await CreateMigratedFactoryAsync(other.DirectoryPath);
        var books = new EfBookRepository(factory, library.DirectoryPath);
        var book = CreateBook("Work", ["Owner", "Pen", "Other"]);
        await books.AddAsync(book, CreateFile(book.Id, Hash(1)), default);
        var before = await books.GetAsync(book.Id, default);
        var repo = new EfAuthorProfileRepository(factory, library.DirectoryPath);
        var authors = (await repo.SearchAsync("", 0, 100, default)).Authors.ToDictionary(a => a.Name);
        var owner = authors["Owner"].Id;
        var pen = authors["Pen"].Id;
        var link = new AuthorAliasChange(owner, "Owner", pen, "Pen", AuthorAliasKind.Pseudonym);
        var loose = new AuthorAliasChange(owner, "Owner", null, "  Another Name  ", AuthorAliasKind.Spelling);
        (await repo.ChangeAliasAsync(link, default)).Should().Be(AliasResult.Saved);
        (await repo.ChangeAliasAsync(loose, default)).Should().Be(AliasResult.Saved);
        (await books.GetAsync(book.Id, default)).Should().BeEquivalentTo(before);
        (await new EfAuthorProfileRepository(factory, other.DirectoryPath).GetAliasesAsync(owner, default)).Should().BeEmpty();

        repo = new(factory, library.DirectoryPath);
        (await repo.GetAliasesAsync(owner, default)).Should().HaveCount(2);
        var match = (await repo.SearchAsync("another", 0, 10, default)).Authors.Single();
        match.Id.Should().Be(owner);
        match.MatchedAlias.Should().Be("Another Name");
        var page = await repo.SearchAsync("pen", 0, 1, default);
        page.TotalCount.Should().Be(2);
        page.Authors.Single().Id.Should().Be(pen);
        (await repo.SearchAsync("pen", 1, 1, default)).Authors.Single().MatchedAlias.Should().Be("Pen");
        var alias = (await repo.GetAliasesAsync(pen, default)).Single();
        alias.OwnerId.Should().Be(owner);
        alias.LinkedBooks.Should().Be(1);
        var edit = link with { Original = alias, Kind = AuthorAliasKind.Alias };
        (await repo.ChangeAliasAsync(edit, default)).Should().Be(AliasResult.Saved);
        (await repo.ChangeAliasAsync(edit with { Remove = true }, default)).Should().Be(AliasResult.Conflict);
        var rename = (await repo.PreviewRenameAsync(pen, default))!;
        (await repo.RenameAsync(rename, "another name", default)).Status.Should().Be(AuthorRenameStatus.NameExists);
        (await repo.RenameAsync(rename, "New Pen", default)).Status.Should().Be(AuthorRenameStatus.Renamed);
        var renamed = (await repo.GetAliasesAsync(pen, default)).Single();
        renamed.Name.Should().Be("New Pen");
        renamed.Kind.Should().Be(AuthorAliasKind.Alias);
        (await repo.ChangeAliasAsync(edit with { Original = renamed, Name = renamed.Name, Remove = true }, default))
            .Should().Be(AliasResult.Saved);
        (await repo.GetAliasesAsync(pen, default)).Should().BeEmpty();
        (await books.GetAsync(book.Id, default))!.Metadata.Authors.Should().Equal("Owner", "New Pen", "Other");
    }

    [Fact]
    public async Task Alias_groups_reject_chains_duplicates_exclusions_and_loss_during_merge_or_cleanup()
    {
        using var library = new TemporaryLibrary();
        var factory = await CreateMigratedFactoryAsync(library.DirectoryPath);
        var books = new EfBookRepository(factory, library.DirectoryPath);
        var book = CreateBook("Work", ["Owner", "Pen", "Other"]);
        await books.AddAsync(book, CreateFile(book.Id, Hash(1)), default);
        var repo = new EfAuthorProfileRepository(factory, library.DirectoryPath);
        var ids = (await repo.SearchAsync("", 0, 100, default)).Authors.ToDictionary(a => a.Name, a => a.Id);
        var owner = ids["Owner"];
        var pen = ids["Pen"];
        Task<AliasResult> Link(string from, string to) =>
            repo.ChangeAliasAsync(new(ids[from], from, ids[to], to, AuthorAliasKind.Alias), default);
        Task<AliasResult> Register(string name) =>
            repo.ChangeAliasAsync(new(owner, "Owner", null, name, AuthorAliasKind.Spelling), default);
        var excluded = AuthorExclusionPair.Create(owner, pen);
        (await repo.ExcludeAsync(excluded, default)).Should().BeTrue();
        (await Link("Owner", "Pen")).Should().Be(AliasResult.Excluded);
        await repo.RestoreAsync(excluded, default);
        (await Link("Owner", "Owner")).Should().Be(AliasResult.Invalid);
        (await Register("Unknown")).Should().Be(AliasResult.Invalid);
        (await Register("  PEN ")).Should().Be(AliasResult.ExistingName);
        (await Register("Free")).Should().Be(AliasResult.Saved);
        (await Register(" free ")).Should().Be(AliasResult.AlreadyLinked);
        (await Link("Owner", "Pen")).Should().Be(AliasResult.Saved);
        (await Link("Owner", "Pen")).Should().Be(AliasResult.AlreadyLinked);
        (await Link("Pen", "Owner")).Should().Be(AliasResult.AlreadyLinked);
        (await Link("Pen", "Other")).Should().Be(AliasResult.AlreadyLinked);
        (await Link("Other", "Owner")).Should().Be(AliasResult.AlreadyLinked);
        (await Link("Other", "Pen")).Should().Be(AliasResult.AlreadyLinked);
        (await repo.ExcludeAsync(excluded, default)).Should().BeFalse();
        var siblings = AuthorExclusionPair.Create(pen, ids["Other"]);
        await repo.ExcludeAsync(siblings, default);
        (await Link("Owner", "Other")).Should().Be(AliasResult.Excluded);
        await repo.RestoreAsync(siblings, default);
        (await Link("Owner", "Other")).Should().Be(AliasResult.Saved);
        (await repo.ExcludeAsync(siblings, default)).Should().BeFalse();
        var preview = (await repo.PreviewMergeAsync([owner, pen], default))!;
        (await repo.MergeAsync(preview, new(owner, null, null, null), null, default)).Status.Should().Be(AuthorMergeStatus.AliasConflict);
        (await repo.MergeAsync(preview, new(pen, null, null, null), null, default)).Status.Should().Be(AuthorMergeStatus.AliasConflict);
        await books.DeleteAsync(book.Id, default);
        (await repo.SearchAsync("", 0, 10, default)).Authors.Should().HaveCount(3).And.OnlyContain(a => a.BookCount == 0);
        (await repo.GetAliasesAsync(owner, default)).Should().HaveCount(3);
        var imported = CreateBook("Imported", ["Free"]);
        await books.AddAsync(imported, CreateFile(imported.Id, Hash(2)), default);
        (await repo.SearchAsync("free", 0, 10, default)).TotalCount.Should().Be(2);
        (await repo.GetAliasesAsync(owner, default)).Single(a => a.Name == "Free").LinkedId.Should().BeNull();
    }
}
