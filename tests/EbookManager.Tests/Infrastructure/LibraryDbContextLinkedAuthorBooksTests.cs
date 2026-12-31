using EbookManager.Application.Authors;
using EbookManager.Application.Books;
using EbookManager.Domain.Authors;
using EbookManager.Infrastructure.Files;
using EbookManager.Infrastructure.Metadata;
using EbookManager.Infrastructure.Persistence.Entities;
using EbookManager.Infrastructure.Persistence.Repositories;
using EbookManager.Presentation.ViewModels;
using FluentAssertions;

namespace EbookManager.Tests.Infrastructure;

public sealed partial class LibraryDbContextTests
{
    [Fact]
    public async Task Linked_author_books_page_distinct_editions_before_loading_all_credits_in_order()
    {
        using var library = new TemporaryLibrary();
        var factory = await CreateMigratedFactoryAsync(library.DirectoryPath);
        var authors = new[] { "Owner", "Pen", "Second", "Guest" }.Select(name =>
            new AuthorEntity { Id = Guid.NewGuid(), Name = name, NormalizedName = name.ToLowerInvariant() }).ToArray();
        await using (var db = factory.Create(library.DirectoryPath))
        {
            for (var i = 0; i < 202; ++i)
            {
                var title = $"Book {Math.Min(i, 199):D3}";
                int[] credits = i switch { 0 => [1, 3, 0], 201 => [3], _ => [i % 3] };
                db.Books.Add(new BookEntity
                {
                    Id = Guid.NewGuid(), Title = title, NormalizedTitle = title.ToLowerInvariant(),
                    Series = "Saga", DuplicateKey = $"key-{i}",
                    BookAuthors = credits.Select((index, order) =>
                        new BookAuthorEntity { Author = authors[index], Order = order }).ToList()
                });
            }
            await db.SaveChangesAsync();
        }
        var repo = new EfAuthorProfileRepository(factory, library.DirectoryPath);
        foreach (var pen in authors.Skip(1).Take(2))
            (await repo.ChangeAliasAsync(new(authors[0].Id, "Owner", pen.Id, pen.Name, AuthorAliasKind.Pseudonym), default))
                .Should().Be(AliasResult.Saved);

        var first = await repo.ListBooksAsync(authors[1].Id, true, 0, 200, default);
        first.TotalCount.Should().Be(201);
        first.Books.Should().HaveCount(200);
        first.Books[0].Authors.Should().Be("Pen, Guest, Owner");
        first.Books[0].Series.Should().Be("Saga");
        var last = await repo.ListBooksAsync(authors[1].Id, true, 200, 200, default);
        last.Books.Should().ContainSingle();
        var all = first.Books.Concat(last.Books).ToArray();
        all.Should().OnlyHaveUniqueItems(b => b.Id);
        all.Select(b => b.Title).Should().BeInAscendingOrder();
        all.Count(b => b.Title == "Book 199").Should().Be(2);
        foreach (var author in authors.Take(3))
            (await repo.ListBooksAsync(author.Id, true, 0, 500, default)).Books.Should().Equal(all);

        using var vm = new AuthorManagementViewModel(repo, new ManagedAuthorPhotoStore(library.DirectoryPath), key => key);
        await vm.SelectAsync(new(authors[1].Id, "Pen", 68));
        vm.TotalBooks.Should().Be(68);
        vm.Biography = "Draft";
        await vm.ShowLinkedBooksAsync(true);
        vm.HasMoreBooks.Should().BeTrue();
        await vm.LoadMoreBooksAsync();
        vm.Books.Should().Equal(all);
        vm.HasMoreBooks.Should().BeFalse();
        await vm.ShowLinkedBooksAsync(false);
        vm.TotalBooks.Should().Be(68);
        vm.Biography.Should().Be("Draft");
        vm.HasChanges.Should().BeTrue();
        (await repo.GetAsync(authors[1].Id, default))!.Biography.Should().BeNull();
    }

    [Fact]
    public async Task Linked_author_books_refresh_after_link_unlink_and_rename_and_ignore_standalone_names()
    {
        using var library = new TemporaryLibrary();
        var factory = await CreateMigratedFactoryAsync(library.DirectoryPath);
        var books = new EfBookRepository(factory, library.DirectoryPath);
        var repo = new EfAuthorProfileRepository(factory, library.DirectoryPath);
        var rename = new AuthorRenameService(repo, new BookService(books, new ManagedLibraryFileStore(library.DirectoryPath),
            new MetadataAdapterResolver([new FallbackMetadataAdapter()]), new TagSidecars(false)));
        using var vm = new AuthorManagementViewModel(repo, new ManagedAuthorPhotoStore(library.DirectoryPath), key => key, rename);
        var index = 0;
        foreach (var name in new[] { "Owner", "Pen", "Second", "Loose" })
        {
            if (name == "Loose")
            {
                await vm.SearchAsync("");
                await vm.SelectAsync(vm.Authors.Single(a => a.Name == "Owner"));
                (await vm.ChangeAliasAsync(new(vm.SelectedAuthorId!.Value, "Owner", null, name, AuthorAliasKind.Alias))).Should().BeTrue();
                vm.HasLinkedProfiles.Should().BeFalse();
            }
            var book = CreateBook(name, [name]);
            await books.AddAsync(book, CreateFile(book.Id, Hash(++index)), default);
        }
        var owner = vm.SelectedAuthorId!.Value;
        AuthorAliasChange Link(string name) => new(owner, vm.Name, vm.Authors.Single(a => a.Name == name).Id,
            name, AuthorAliasKind.Spelling);
        AuthorAliasChange Unlink(string name) => Link(name) with
        {
            Original = vm.Aliases.Single(a => a.Name == name).Link, Remove = true
        };
        (await vm.ChangeAliasAsync(Link("Pen"))).Should().BeTrue();
        await vm.ShowLinkedBooksAsync(true);
        vm.TotalBooks.Should().Be(2);
        (await vm.ChangeAliasAsync(Link("Second"))).Should().BeTrue();
        vm.TotalBooks.Should().Be(3);
        vm.Authors.Should().OnlyContain(a => a.BookCount == 1);
        (await vm.ChangeAliasAsync(Unlink("Second"))).Should().BeTrue();
        vm.Books.Select(b => b.Title).Should().Equal("Owner", "Pen");
        (await vm.RenameAsync((await vm.PreviewRenameAsync())!, "Renamed")).Should().BeTrue();
        vm.IncludeLinkedBooks.Should().BeTrue();
        vm.Books.Select(b => b.Authors).Should().Equal("Renamed", "Pen");
        await vm.SearchAsync("");
        (await vm.ChangeAliasAsync(Unlink("Pen"))).Should().BeTrue();
        vm.IncludeLinkedBooks.Should().BeFalse();
        vm.HasLinkedProfiles.Should().BeFalse();
        vm.Books.Single().Authors.Should().Be("Renamed");
        vm.TotalBooks.Should().Be(1);
    }
}
