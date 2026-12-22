using CommunityToolkit.Mvvm.ComponentModel;
using EbookManager.Domain.Abstractions;
using EbookManager.Domain.Authors;

namespace EbookManager.Presentation.ViewModels;

public sealed record AliasKindOption(AuthorAliasKind Value, string Label);

public sealed partial class AuthorAliasEditorViewModel : ObservableObject, IDisposable
{
    private readonly IAuthorAliasRepository repository;
    private readonly Func<string, string> localize;
    private readonly CancellationTokenSource lifetime = new();
    private readonly Guid ownerId;
    private readonly AuthorAlias? original;
    private int version;
    private int loaded;
    private int total;

    public AuthorAliasEditorViewModel(IAuthorAliasRepository repository, Func<string, string> localize,
        Guid id, string name, AuthorAlias? original)
    {
        this.repository = repository;
        this.localize = localize;
        this.original = original;
        ownerId = original?.OwnerId ?? id;
        OwnerName = original?.OwnerName ?? name;
        Kinds = Enum.GetValues<AuthorAliasKind>().Select(kind => new AliasKindOption(kind, localize("AliasKind" + kind))).ToArray();
        kind = Kinds.Single(k => k.Value == (original?.Kind ?? AuthorAliasKind.Alias));
        loose = original is { LinkedId: null };
        newName = original?.Name ?? "";
    }

    public string OwnerName { get; }
    public bool Adding => original is null;
    public bool FixedLink => original?.LinkedId != null;
    public IReadOnlyList<AliasKindOption> Kinds { get; }
    [ObservableProperty] private AliasKindOption kind;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(CanSave))] private bool loose;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(CanSave))] private string newName;
    [ObservableProperty] private IReadOnlyList<AuthorSummary> candidates = [];
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(CanSave))] private AuthorSummary? selected;
    [ObservableProperty] private string error = "";
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(CanSave))] [NotifyPropertyChangedFor(nameof(HasMore))] private bool searching;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(CanSave))] private bool saving;
    public bool CanSave => !Saving && (Loose ? !string.IsNullOrWhiteSpace(NewName) : FixedLink || (!Searching && Selected != null));
    public bool HasMore => !Searching && loaded < total;

    public AuthorAliasChange Change => new(ownerId, OwnerName, Loose ? null : original?.LinkedId ?? Selected!.Id,
        Loose ? NewName : original?.Name ?? Selected!.Name, Kind.Value, original);

    public async Task SearchAsync(string query, bool append = false)
    {
        if (!Adding || Saving) return;
        var request = ++version;
        var token = lifetime.Token;
        Searching = true;
        Error = "";
        if (!append) { Candidates = []; Selected = null; loaded = total = 0; }
        try
        {
            if (!append && query.Length > 0) await Task.Delay(180, token);
            if (request != version) return;
            var skip = loaded;
            var page = await Task.Run(() => repository.SearchAliasCandidatesAsync(query, skip, 100, token), token);
            if (request != version || token.IsCancellationRequested) return;
            total = page.TotalCount;
            loaded += page.Authors.Count;
            Candidates = Candidates.Concat(page.Authors.Where(a => a.Id != ownerId)).ToArray();
        }
        catch (OperationCanceledException) { }
        catch (Exception) { if (request == version) Error = localize("AuthorProfileLoadFailed"); }
        finally { if (request == version) Searching = false; }
    }

    public void Dispose()
    {
        ++version;
        lifetime.Cancel();
        lifetime.Dispose();
    }
}
