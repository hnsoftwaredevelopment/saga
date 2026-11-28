using EbookManager.Domain.Authors;
using EbookManager.Infrastructure.Persistence.Entities;
using EbookManager.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace EbookManager.Tests.Infrastructure;

public sealed partial class LibraryDbContextTests
{
    [Fact]
    public async Task Author_exclusion_is_symmetric_persistent_library_local_and_restorable()
    {
        using var library = new TemporaryLibrary();
        using var otherLibrary = new TemporaryLibrary();
        var factory = await CreateMigratedFactoryAsync(library.DirectoryPath);
        await CreateMigratedFactoryAsync(otherLibrary.DirectoryPath);
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        await using (var context = factory.Create(library.DirectoryPath))
        {
            context.Authors.AddRange(new AuthorEntity { Id = first, Name = "J. Nowee", NormalizedName = "j. nowee" },
                new AuthorEntity { Id = second, Name = "Johannes Nowee", NormalizedName = "johannes nowee" });
            await context.SaveChangesAsync();
        }
        var repository = new EfAuthorProfileRepository(factory, library.DirectoryPath);
        var pair = AuthorExclusionPair.Create(first, second);
        (await repository.ExcludeAsync(pair, default)).Should().BeTrue();
        (await repository.ExcludeAsync(AuthorExclusionPair.Create(second, first), default)).Should().BeTrue();
        (await new EfAuthorProfileRepository(factory, library.DirectoryPath).LoadExclusionsAsync(default)).Should().Equal(pair);
        (await new EfAuthorProfileRepository(factory, otherLibrary.DirectoryPath).LoadExclusionsAsync(default)).Should().BeEmpty();
        await using (var context = factory.Create(library.DirectoryPath))
        {
            (await context.Authors.CountAsync()).Should().Be(2);
            await context.Authors.Where(author => author.Id == first).ExecuteUpdateAsync(setters => setters.SetProperty(author => author.Name, "Jan Nowee"));
        }
        (await repository.LoadExclusionsAsync(default)).Should().Equal(pair);
        await repository.RestoreAsync(pair, default);
        (await repository.LoadExclusionsAsync(default)).Should().BeEmpty();
        (await repository.ExcludeAsync(AuthorExclusionPair.Create(first, Guid.NewGuid()), default)).Should().BeFalse();
        await repository.ExcludeAsync(pair, default);
        await using (var context = factory.Create(library.DirectoryPath))
            await context.Authors.Where(author => author.Id == second).ExecuteDeleteAsync();
        (await repository.LoadExclusionsAsync(default)).Should().BeEmpty();
    }
}
