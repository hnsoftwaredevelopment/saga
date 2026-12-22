using CommunityToolkit.Mvvm.ComponentModel;
using EbookManager.Application.Authors;
using EbookManager.Domain.Authors;
using EbookManager.Domain.Abstractions;
using System.Globalization;

namespace EbookManager.Presentation.ViewModels;

public sealed record AuthorDuplicateRow(AuthorDuplicateCandidate Candidate, string Reason)
{
    public AuthorSummary First => Candidate.First;
    public AuthorSummary Second => Candidate.Second;
}

public sealed partial class AuthorDuplicatesViewModel(IAuthorDuplicateIndex index, Func<string, string> localize,
    IAuthorExclusionRepository? exclusions = null) : ObservableObject, IDisposable
{
    private readonly CancellationTokenSource lifetime = new();
    private CancellationTokenSource? search;
    private IReadOnlyList<AuthorSummary>? authors;
    private HashSet<AuthorExclusionPair> excluded = [];
    private int version;
    private bool disposed;
    private string query = "";
    [ObservableProperty] private IReadOnlyList<AuthorDuplicateRow> candidates = [];
    [ObservableProperty] private int totalAuthors;
    [ObservableProperty] private string statusMessage = "";
    [ObservableProperty] private bool isError;
    [ObservableProperty] private string lastActionMessage = "";
    [ObservableProperty] private bool lastActionIsError;
    [ObservableProperty] private IReadOnlyList<AuthorBook> warnings = [];
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(CanCompare))] [NotifyPropertyChangedFor(nameof(CanChooseDifferent))] [NotifyPropertyChangedFor(nameof(CanRestore))] private AuthorDuplicateRow? selected;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(IsWorking))] [NotifyPropertyChangedFor(nameof(CanBrowse))] [NotifyPropertyChangedFor(nameof(CanSearch))] [NotifyPropertyChangedFor(nameof(CanCompare))] private bool isComparing;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(IsWorking))] [NotifyPropertyChangedFor(nameof(CanBrowse))] [NotifyPropertyChangedFor(nameof(CanCompare))] private bool isLoading;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(IsWorking))] [NotifyPropertyChangedFor(nameof(CanBrowse))] [NotifyPropertyChangedFor(nameof(CanCompare))] private bool isSearching;
    public bool IsWorking => IsLoading || IsSearching || IsComparing;
    public bool CanBrowse => !disposed && !IsWorking;
    public bool CanSearch => !disposed && !IsComparing;
    public bool CanChooseDifferent => exclusions is not null && !ShowIgnored && CanSelectPair;
    public bool CanRestore => exclusions is not null && ShowIgnored && CanSelectPair;
    public bool CanManageIgnored => exclusions is not null && CanBrowse;
    private bool CanSelectPair => !disposed && !IsWorking && Selected is not null && Candidates.Contains(Selected);
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(CanCompare))] [NotifyPropertyChangedFor(nameof(CanChooseDifferent))] [NotifyPropertyChangedFor(nameof(CanRestore))] private bool showIgnored;
    public string Query => query;
    public bool CanCompare => !ShowIgnored && CanSelectPair;

    partial void OnIsLoadingChanged(bool value) => NotifyExclusionActions();
    partial void OnIsSearchingChanged(bool value) => NotifyExclusionActions();
    partial void OnIsComparingChanged(bool value) => NotifyExclusionActions();

    private void NotifyExclusionActions()
    {
        OnPropertyChanged(nameof(CanChooseDifferent));
        OnPropertyChanged(nameof(CanRestore));
        OnPropertyChanged(nameof(CanManageIgnored));
    }

    public async Task ReloadAsync(string? searchText = null)
    {
        if (disposed || IsLoading) return;
        if (searchText is not null) query = searchText;
        search?.Cancel();
        var current = ++version;
        IsLoading = true;
        IsSearching = false;
        authors = null;
        Selected = null;
        Candidates = [];
        StatusMessage = localize("AuthorDuplicatesLoading");
        IsError = false;
        try
        {
            var loaded = await Task.Run(() => index.LoadAsync(lifetime.Token), lifetime.Token);
            var ignored = exclusions is null ? [] : await Task.Run(() => exclusions.LoadExclusionsAsync(lifetime.Token), lifetime.Token);
            if (disposed || current != version) return;
            authors = loaded;
            excluded = ignored.ToHashSet();
            TotalAuthors = loaded.Count;
        }
        catch (OperationCanceledException) { }
        catch (Exception) { if (!disposed) { StatusMessage = localize("AuthorDuplicatesLoadFailed"); IsError = true; } }
        finally { if (!disposed && current == version) IsLoading = false; }
        if (!disposed && authors is not null) await SearchAsync(query);
    }

    public async Task SearchAsync(string text)
    {
        if (disposed) return;
        query = text;
        if (authors is null) return;
        var snapshot = authors;
        search?.Cancel();
        search?.Dispose();
        var cancellation = search = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
        var token = cancellation.Token;
        var current = ++version;
        IsSearching = true;
        Selected = null;
        IsError = false;
        try
        {
            if (ShowIgnored)
            {
                var pairs = excluded.ToArray();
                var rows = await Task.Run(() => IgnoredRows(snapshot, pairs, text, token), token);
                if (disposed || current != version) return;
                Candidates = rows;
                StatusMessage = string.Format(CultureInfo.CurrentCulture, localize("AuthorIgnoredCount"), rows.Length);
                return;
            }
            var excludedSnapshot = excluded;
            var found = await Task.Run(() => AuthorDuplicateFinder.Find(snapshot, text, token: token, excluded: excludedSnapshot), token);
            if (disposed || current != version) return;
            Candidates = found.Candidates.Select(candidate => new AuthorDuplicateRow(candidate,
                localize(candidate.Reason == AuthorDuplicateReason.NameFormatting ? "AuthorDuplicatesFormatting" : "AuthorDuplicatesInitials"))).ToArray();
            StatusMessage = found.Truncated ? localize("AuthorDuplicatesLimit") : Candidates.Count == 0
                ? localize("AuthorDuplicatesNone") : string.Format(CultureInfo.CurrentCulture, localize("AuthorDuplicatesCount"), Candidates.Count, TotalAuthors);
        }
        catch (OperationCanceledException) { }
        catch (Exception) { if (!disposed && current == version) { StatusMessage = localize("AuthorDuplicatesLoadFailed"); IsError = true; Candidates = []; } }
        finally { if (!disposed && current == version) IsSearching = false; }
    }

    private AuthorDuplicateRow[] IgnoredRows(IReadOnlyList<AuthorSummary> snapshot, AuthorExclusionPair[] pairs, string text, CancellationToken token)
    {
        var byId = snapshot.ToDictionary(author => author.Id);
        var result = new List<AuthorDuplicateRow>();
        foreach (var pair in pairs)
        {
            token.ThrowIfCancellationRequested();
            if (!byId.TryGetValue(pair.FirstId, out var first) || !byId.TryGetValue(pair.SecondId, out var second)) continue;
            if (!first.Name.Contains(text.Trim(), StringComparison.CurrentCultureIgnoreCase) &&
                !second.Name.Contains(text.Trim(), StringComparison.CurrentCultureIgnoreCase)) continue;
            result.Add(new(new(first, second, AuthorDuplicateReason.NameFormatting), localize("AuthorDifferent")));
        }
        return result.OrderBy(row => row.First.Name, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(row => row.Second.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
    }

    public async Task ChangeExclusionAsync()
    {
        if (exclusions is null || !(CanRestore || CanChooseDifferent) || Selected is not { } row) return;
        var pair = AuthorExclusionPair.Create(row.First.Id, row.Second.Id);
        var restoring = ShowIgnored;
        search?.Cancel();
        ++version;
        IsComparing = true;
        var committed = false;
        try
        {
            if (restoring) await Task.Run(() => exclusions.RestoreAsync(pair, lifetime.Token), lifetime.Token);
            else if (!await Task.Run(() => exclusions.ExcludeAsync(pair, lifetime.Token), lifetime.Token))
            {
                if (!disposed) { LastActionMessage = localize("AliasDifferentBlocked"); LastActionIsError = true; }
                return;
            }
            committed = true;
            if (disposed) return;
            LastActionMessage = localize(restoring ? "AuthorIgnoredRestored" : "AuthorDifferentSaved");
            LastActionIsError = false;
        }
        catch (OperationCanceledException) { }
        catch (Exception)
        {
            if (!disposed) { LastActionMessage = localize("AuthorIgnoredFailed"); LastActionIsError = true; }
        }
        finally { if (!disposed) IsComparing = false; }
        if (committed && !disposed) await ReloadAsync();
    }
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        ++version;
        lifetime.Cancel(); search?.Cancel(); search?.Dispose(); lifetime.Dispose();
    }
}
