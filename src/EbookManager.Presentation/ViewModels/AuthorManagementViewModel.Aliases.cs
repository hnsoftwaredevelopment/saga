using CommunityToolkit.Mvvm.ComponentModel;
using EbookManager.Domain.Abstractions;
using EbookManager.Domain.Authors;

namespace EbookManager.Presentation.ViewModels;

public sealed record AliasRow(AuthorAlias Link, string Name, string Relation, int Books, Guid? Destination);

public sealed partial class AuthorManagementViewModel
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAddAlias))]
    [NotifyPropertyChangedFor(nameof(HasLinkedProfiles))]
    private IReadOnlyList<AliasRow> aliases = [];

    public string CurrentQuery => currentQuery;
    public bool CanAddAlias => repository is IAuthorAliasRepository && !Aliases.Any(a => a.Link.LinkedId == SelectedAuthorId);

    private async Task<AliasRow[]> ReadAliasesAsync(Guid id)
    {
        if (repository is not IAuthorAliasRepository store) return [];
        var links = await Task.Run(() => store.GetAliasesAsync(id, lifetime.Token), lifetime.Token);
        return links.Select(link =>
        {
            var reverse = link.LinkedId == id;
            var kind = localize("AliasKind" + link.Kind);
            return reverse
                ? new AliasRow(link, link.OwnerName, localize("AliasReverse" + link.Kind), link.OwnerBooks, link.OwnerId)
                : new AliasRow(link, link.Name, kind, link.LinkedBooks, link.LinkedId);
        }).ToArray();
    }

    public AuthorAliasEditorViewModel CreateAliasEditor(AuthorAlias? link) =>
        new((IAuthorAliasRepository)repository, localize, original!.Id, original.Name, link);

    public async Task<bool> ChangeAliasAsync(AuthorAliasChange change)
    {
        if (!CanEdit || IsSearching || HasChanges || repository is not IAuthorAliasRepository store ||
            (SelectedAuthorId != change.OwnerId && (change.Original is null || SelectedAuthorId != change.Original.LinkedId)))
            return false;

        var id = original!.Id;
        IsBusy = true;
        var committed = false;
        try
        {
            var result = await Task.Run(() => store.ChangeAliasAsync(change, lifetime.Token), lifetime.Token);
            committed = result == AliasResult.Saved;
            if (disposed) return committed;
            if (!committed)
            {
                SetStatus("Alias" + result, true);
                return false;
            }
            await RefreshAuthorBooksAsync(id);
            if (!await SearchCoreAsync(currentQuery)) { SetStatus("AliasRefreshFailed", true); return true; }
            if (Authors.FirstOrDefault(x => x.Id == id) is { } selected) SetMergeAuthors([selected]);
            SetStatus("AliasSaved", false);
            return true;
        }
        catch (OperationCanceledException) { return committed; }
        catch (Exception)
        {
            if (!disposed) SetStatus(committed ? "AliasRefreshFailed" : "AuthorIgnoredFailed", true);
            return committed;
        }
        finally { if (!disposed) IsBusy = false; }
    }

    public async Task<bool> OpenAliasAsync(AliasRow row)
    {
        if (!CanEdit || IsSearching || HasChanges || !Aliases.Contains(row) || row.Destination is not Guid id) return false;
        if (!await SearchCoreAsync(row.Name)) return false;
        if (Authors.FirstOrDefault(a => a.Id == id) is not { } target)
        {
            SetStatus("AliasConflict", true);
            return false;
        }
        SetMergeAuthors([target]);
        await SelectAsync(target);
        return SelectedAuthorId == id;
    }
}
