using CommunityToolkit.Mvvm.ComponentModel;
using EbookManager.Application.Authors;
using EbookManager.Domain.Abstractions;
using EbookManager.Domain.Authors;

namespace EbookManager.Presentation.ViewModels;

public sealed partial class AuthorManagementViewModel(
    IAuthorProfileRepository repository, IAuthorPhotoStore photos, Func<string, string> localize,
    IAuthorRenameService? renameService = null, IAuthorMergeService? mergeService = null) : ObservableObject, IDisposable
{
    private readonly CancellationTokenSource lifetime = new();
    private readonly AuthorProfileService service = new(repository, photos);
    private AuthorProfile? original;
    private byte[]? newPhoto;
    private bool removePhoto;
    private int selectionVersion;
    private int searchVersion;
    private bool disposed;
    private string currentQuery = "";

    [ObservableProperty] private IReadOnlyList<AuthorSummary> authors = [];
    [ObservableProperty] private IReadOnlyList<AuthorBook> books = [];
    [ObservableProperty] private int totalAuthors;
    [ObservableProperty] private int totalBooks;
    private const int BookPageSize = 200;
    public bool IncludeLinkedBooks { get; private set; }
    public bool HasLinkedProfiles => Aliases.Any(a => a.Destination.HasValue);
    [ObservableProperty] private string name = "";
    [ObservableProperty] private string biography = "";
    [ObservableProperty] private string website = "";
    [ObservableProperty] private byte[]? photoBytes;
    [ObservableProperty] private string statusMessage = "";
    [ObservableProperty] private bool isError;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanEdit))]
    [NotifyPropertyChangedFor(nameof(CanSave))]
    [NotifyPropertyChangedFor(nameof(CanBrowse))]
    [NotifyPropertyChangedFor(nameof(IsWorking))]
    [NotifyPropertyChangedFor(nameof(CanOpenWebsite))]
    [NotifyPropertyChangedFor(nameof(CanRemovePhoto))]
    [NotifyPropertyChangedFor(nameof(CanRename))]
    [NotifyPropertyChangedFor(nameof(CanMerge))]
    [NotifyPropertyChangedFor(nameof(CanChooseAuthors))]
    [NotifyPropertyChangedFor(nameof(CanFindDuplicates))]
    private bool isBusy;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsWorking))]
    [NotifyPropertyChangedFor(nameof(CanChooseAuthors))]
    [NotifyPropertyChangedFor(nameof(CanFindDuplicates))]
    [NotifyPropertyChangedFor(nameof(CanMerge))]
    private bool isSearching;

    public bool HasProfile => original is not null;
    public Guid? SelectedAuthorId => original?.Id;
    public bool CanEdit => HasProfile && !IsBusy && !disposed && MergeSelectionCount <= 1;
    public bool CanBrowse => !IsBusy && !disposed;
    public bool CanChooseAuthors => CanBrowse && !IsSearching;
    public bool IsWorking => IsBusy || IsSearching;
    public bool CanSave => CanEdit && HasChanges;
    public bool CanOpenWebsite => CanEdit && !string.IsNullOrWhiteSpace(Website) && AuthorProfileValidation.IsValidWebsite(Website.Trim());
    public bool CanRemovePhoto => CanEdit && (newPhoto is not null || (!removePhoto && original?.PhotoRelativePath is not null));
    public bool HasChanges => original is not null &&
        (AuthorProfileValidation.NormalizeOptional(Biography) != original.Biography ||
         AuthorProfileValidation.NormalizeOptional(Website) != original.WebsiteUrl || newPhoto is not null || removePhoto);
    public bool HasMoreAuthors => Authors.Count < TotalAuthors;
    public bool HasMoreBooks => Books.Count < TotalBooks;

    partial void OnBiographyChanged(string value) => DraftChanged();
    partial void OnWebsiteChanged(string value) => DraftChanged();
    private void DraftChanged()
    {
        OnPropertyChanged(nameof(HasChanges));
        OnPropertyChanged(nameof(CanSave));
        OnPropertyChanged(nameof(CanOpenWebsite));
        OnPropertyChanged(nameof(CanRemovePhoto));
        OnPropertyChanged(nameof(CanRename));
        OnPropertyChanged(nameof(CanMerge));
    }

    public Task SearchAsync(string query, bool append = false) => CanBrowse ? SearchCoreAsync(query, append) : Task.CompletedTask;

    private async Task<bool> SearchCoreAsync(string query, bool append = false)
    {
        if (disposed) return false;
        if (!append) SetMergeAuthors([]);
        var version = ++searchVersion;
        currentQuery = query;
        IsSearching = true;
        try
        {
            var page = await Task.Run(() => repository.SearchAsync(query, append ? Authors.Count : 0, 200, lifetime.Token), lifetime.Token);
            if (disposed || version != searchVersion) return false;
            Authors = append ? Authors.Concat(page.Authors).ToArray() : page.Authors;
            TotalAuthors = page.TotalCount;
            OnPropertyChanged(nameof(HasMoreAuthors));
            return true;
        }
        catch (OperationCanceledException) { return false; }
        catch (Exception) { if (!disposed && version == searchVersion) SetStatus("AuthorProfileLoadFailed", true); return false; }
        finally { if (!disposed && version == searchVersion) IsSearching = false; }
    }

    public async Task SelectAsync(AuthorSummary author)
    {
        if (disposed || HasChanges || renaming || merging) return;
        var version = ++selectionVersion;
        IsBusy = true;
        original = null;
        Aliases = [];
        SetBookPage(new([], 0), false);
        ApplyProfile(null);
        RenameWarnings = [];
        SetStatus("", false);
        try
        {
            var profile = await Task.Run(() => repository.GetAsync(author.Id, lifetime.Token), lifetime.Token);
            var links = await ReadAliasesAsync(author.Id);
            var authorBooks = await ReadBookPageAsync(author.Id, false);
            byte[]? photo = null;
            var photoFailed = false;
            if (profile?.PhotoRelativePath is not null)
            {
                try { photo = await photos.ReadAsync(author.Id, profile.PhotoRelativePath, lifetime.Token); }
                catch (OperationCanceledException) { throw; }
                catch (Exception) { photoFailed = true; }
            }
            if (disposed || version != selectionVersion) return;
            original = profile;
            Aliases = links;
            SetBookPage(authorBooks, false);
            ApplyProfile(photo);
            if (profile is null) SetStatus("AuthorProfileConflict", true);
            else if (photoFailed) SetStatus("AuthorPhotoLoadFailed", true);
        }
        catch (OperationCanceledException) { }
        catch (Exception) { if (!disposed && version == selectionVersion) SetStatus("AuthorProfileLoadFailed", true); }
        finally { if (!disposed && version == selectionVersion) IsBusy = false; }
    }

    private Task<AuthorBookPage> ReadBookPageAsync(Guid id, bool includeLinked, int skip = 0) =>
        Task.Run(() => repository.ListBooksAsync(id, includeLinked, skip, BookPageSize, lifetime.Token), lifetime.Token);

    private void SetBookPage(AuthorBookPage page, bool includeLinked, bool append = false)
    {
        IncludeLinkedBooks = includeLinked;
        Books = append ? Books.Concat(page.Books).ToArray() : page.Books;
        TotalBooks = page.TotalCount;
        OnPropertyChanged(nameof(IncludeLinkedBooks));
        OnPropertyChanged(nameof(HasMoreBooks));
    }

    public Task LoadMoreBooksAsync() => LoadBooksAsync(IncludeLinkedBooks, true);
    public Task ShowLinkedBooksAsync(bool includeLinked) => LoadBooksAsync(includeLinked, false);

    private async Task LoadBooksAsync(bool includeLinked, bool append)
    {
        if (!CanEdit || (append && !HasMoreBooks) || (includeLinked && !HasLinkedProfiles)) return;
        var id = original!.Id;
        var version = selectionVersion;
        IsBusy = true;
        try
        {
            var page = await ReadBookPageAsync(id, includeLinked, append ? Books.Count : 0);
            if (!disposed && version == selectionVersion) SetBookPage(page, includeLinked, append);
        }
        catch (OperationCanceledException) { }
        catch (Exception)
        {
            if (!disposed && version == selectionVersion) SetStatus("AuthorProfileLoadFailed", true);
        }
        finally
        {
            if (!disposed && version == selectionVersion)
            {
                // Restore the one-way checkbox binding if reading the requested scope failed.
                if (includeLinked != IncludeLinkedBooks) OnPropertyChanged(nameof(IncludeLinkedBooks));
                IsBusy = false;
            }
        }
    }

    // After a committed change stale credits must not remain visible if the refresh fails.
    private async Task RefreshAuthorBooksAsync(Guid id, bool retainLoadedPages = false)
    {
        var requested = retainLoadedPages ? Books.Count : BookPageSize;
        var includeLinked = IncludeLinkedBooks;
        SetBookPage(new([], 0), false);
        Aliases = [];
        Aliases = await ReadAliasesAsync(id);
        includeLinked &= HasLinkedProfiles;
        var page = await ReadBookPageAsync(id, includeLinked);
        if (requested > page.Books.Count && page.Books.Count < page.TotalCount)
        {
            var loaded = page.Books.ToList();
            while (loaded.Count < Math.Min(requested, page.TotalCount))
            {
                var next = await ReadBookPageAsync(id, includeLinked, loaded.Count);
                if (next.Books.Count == 0) break;
                loaded.AddRange(next.Books);
            }
            page = page with { Books = loaded };
        }
        SetBookPage(page, includeLinked);
    }

    public void SetPhoto(byte[] jpeg)
    {
        if (!CanEdit) return;
        newPhoto = jpeg.ToArray();
        removePhoto = false;
        PhotoBytes = newPhoto;
        DraftChanged();
    }

    public void RemovePhoto()
    {
        if (!CanEdit) return;
        newPhoto = null;
        removePhoto = original?.PhotoRelativePath is not null;
        PhotoBytes = null;
        DraftChanged();
    }

    public void DiscardChanges() => ApplyProfile(null, preservePhoto: true);

    private void ApplyProfile(byte[]? photo, bool preservePhoto = false)
    {
        newPhoto = null;
        removePhoto = false;
        Name = original?.Name ?? "";
        Biography = original?.Biography ?? "";
        Website = original?.WebsiteUrl ?? "";
        if (!preservePhoto) savedPhoto = photo;
        PhotoBytes = savedPhoto;
        OnPropertyChanged(nameof(HasProfile));
        OnPropertyChanged(nameof(SelectedAuthorId));
        OnPropertyChanged(nameof(CanAddAlias));
        OnPropertyChanged(nameof(CanEdit));
        OnPropertyChanged(nameof(HasMoreBooks));
        DraftChanged();
    }
    private byte[]? savedPhoto;

    public async Task<bool> SaveAsync()
    {
        if (!CanSave) return !HasChanges;
        if (!AuthorProfileValidation.IsValidWebsite(Website) || Biography.Length > 10000)
        {
            SetStatus("AuthorProfileInvalid", true);
            return false;
        }
        IsBusy = true;
        try
        {
            var result = await Task.Run(() => service.SaveAsync(original!, Biography, Website, newPhoto, removePhoto, lifetime.Token), lifetime.Token);
            if (disposed) return false;
            if (result.Status == AuthorProfileSaveStatus.Conflict)
            {
                SetStatus("AuthorProfileConflict", true);
                return false;
            }
            original = result.Profile;
            ApplyProfile(PhotoBytes);
            SetStatus(result.CleanupWarning ? "AuthorProfileCleanupWarning" : "AuthorProfileSaved", result.CleanupWarning);
            await SearchCoreAsync(currentQuery);
            if (Authors.FirstOrDefault(author => author.Id == original?.Id) is { } savedAuthor) SetMergeAuthors([savedAuthor]);
            return true;
        }
        catch (OperationCanceledException) { return false; }
        catch (Exception) { if (!disposed) SetStatus("AuthorProfileSaveFailed", true); return false; }
        finally { if (!disposed) IsBusy = false; }
    }

    public void SetStatus(string key, bool error)
    {
        StatusMessage = key.Length == 0 ? "" : localize(key);
        IsError = error;
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        lifetime.Cancel();
        lifetime.Dispose();
    }
}
