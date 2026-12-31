using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using EbookManager.App.Localization;
using EbookManager.App.Views;
using EbookManager.Domain.Authors;
using EbookManager.Infrastructure.Files;
using EbookManager.Infrastructure.Persistence;
using EbookManager.Infrastructure.Persistence.Entities;
using EbookManager.Infrastructure.Persistence.Repositories;
using EbookManager.Presentation.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace EbookManager.WpfSmokeTests;

internal static class AuthorAliasSmoke
{
    public static async Task RunAsync()
    {
        var dir = Directory.CreateTempSubdirectory("SagaAliases-");
        try
        {
            var factory = new LibraryDbContextFactory();
            await using (var db = factory.Create(dir.FullName))
            {
                await db.Database.MigrateAsync();
                var authors = new[] { "Alex Winter", "Robin North" }.Select(name =>
                    new AuthorEntity { Id = Guid.NewGuid(), Name = name, NormalizedName = name.ToLowerInvariant(), Biography = name }).ToArray();
                void AddBook(string title, params AuthorEntity[] credits) => db.Books.Add(new BookEntity
                {
                    Id = Guid.NewGuid(), Title = title, NormalizedTitle = title.ToLowerInvariant(), DuplicateKey = title,
                    BookAuthors = credits.Select((a, i) => new BookAuthorEntity { Author = a, Order = i }).ToList()
                });
                AddBook("First Snow", authors[0]);
                AddBook("North Wind", authors[1]);
                AddBook("Winter Sky", authors[1], authors[0]);
                await db.SaveChangesAsync();
            }
            var repo = new EfAuthorProfileRepository(factory, dir.FullName);
            using var vm = new AuthorManagementViewModel(repo, new ManagedAuthorPhotoStore(dir.FullName), key => LocalizedStrings.Current[key]);
            var window = new AuthorManagementWindow(vm);
            try
            {
                window.Show();
                window.Activate();
                await UntilAsync(() => vm.Authors.Count == 2 && !vm.IsWorking);
                var list = (ListBox)window.FindName("AuthorsList");
                list.SelectedIndex = 0;
                await UntilAsync(() => vm.CanEdit);
                var owner = vm.SelectedAuthorId;
                var toggle = (CheckBox)window.FindName("LinkedBooksToggle");
                var grid = (DataGrid)window.FindName("AuthorBooksGrid");
                Require(!toggle.IsVisible && vm.TotalBooks == 2, "Unlinked author should only see own books.");
                async Task ToggleBooksAsync(bool combined)
                {
                    Require(toggle.IsVisible && toggle.Focus(), "Linked books switch is not accessible.");
                    var source = PresentationSource.FromVisual(toggle);
                    foreach (var routed in new[] { Keyboard.KeyDownEvent, Keyboard.KeyUpEvent })
                        toggle.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, Environment.TickCount, Key.Space)
                            { RoutedEvent = routed });
                    await UntilAsync(() => !vm.IsWorking && vm.IncludeLinkedBooks == combined);
                    Require(toggle.IsChecked == combined && grid.Items.Count == (combined ? 3 : 2) &&
                        vm.TotalBooks == grid.Items.Count, "Wrong checkbox, rows or count.");
                    Require(vm.Books.Last().Authors == "Robin North, Alex Winter", "Shared credits are out of order.");
                }
                var aliases = (ListBox)window.FindName("AliasList");
                var add = (Button)window.FindName("AddAliasButton");
                var open = (Button)window.FindName("OpenAliasButton");
                var edit = (Button)window.FindName("EditAliasButton");
                Require(add.IsEnabled && !open.IsEnabled && !edit.IsEnabled, "Unexpected initial alias actions.");

                async Task EditAsync(Button caller, Func<AuthorAliasWindow, Task> action)
                {
                    async Task HandleAsync()
                    {
                        await UntilAsync(() => System.Windows.Application.Current.Windows.OfType<AuthorAliasWindow>().Any(w => w.IsLoaded));
                        var dialog = System.Windows.Application.Current.Windows.OfType<AuthorAliasWindow>().Single();
                        try
                        {
                            await action(dialog);
                            await UntilAsync(() => !dialog.IsVisible);
                        }
                        finally { if (dialog.IsVisible) dialog.Close(); }
                    }
                    caller.Focus();
                    var handler = HandleAsync();
                    Click(caller);
                    await handler;
                    await UntilAsync(() => !vm.IsWorking);
                }

                await EditAsync(add, dialog =>
                {
                    ((RadioButton)dialog.FindName("Loose")).IsChecked = true;
                    ((TextBox)dialog.FindName("NameBox")).Text = "Cancelled";
                    dialog.DialogResult = false;
                    return Task.CompletedTask;
                });
                Require(vm.Aliases.Count == 0 && add.IsKeyboardFocusWithin, "Cancel altered aliases or lost focus.");
                await EditAsync(add, async dialog =>
                {
                    var query = (TextBox)dialog.FindName("Query");
                    query.Text = "Rob";
                    var matches = (ListBox)dialog.FindName("Matches");
                    await UntilAsync(() => matches.Items.Count == 1);
                    Require(query.IsKeyboardFocusWithin, "Candidate search stole keyboard focus.");
                    matches.SelectedIndex = 0;
                    ((ComboBox)dialog.FindName("KindBox")).SelectedIndex = 1;
                    Capture(dialog, "alias-editor");
                    Click((Button)dialog.FindName("SaveAlias"));
                });
                Require(vm.Aliases.Single().Link.Kind == AuthorAliasKind.Pseudonym && open.IsEnabled, "Linked author missing.");
                vm.Biography = "Unsaved";
                await ToggleBooksAsync(true);
                Require(vm.Biography == "Unsaved" && vm.HasChanges, "Toggle lost an unsaved draft.");
                vm.DiscardChanges();
                Click(open);
                await UntilAsync(() => vm.Name == "Robin North" && !vm.IsWorking);
                Require(!add.IsEnabled && vm.Aliases.Single().Destination == owner, "Reverse link or chain guard missing.");
                Require(toggle.IsChecked == false && vm.TotalBooks == 2, "Profile switch did not reset the book scope.");
                await ToggleBooksAsync(true);
                await ToggleBooksAsync(false);
                aliases.SelectedIndex = 0;
                Click(open);
                await UntilAsync(() => vm.SelectedAuthorId == owner && !vm.IsWorking);

                await EditAsync(add, async dialog =>
                {
                    ((RadioButton)dialog.FindName("Loose")).IsChecked = true;
                    await IdleAsync();
                    var name = (TextBox)dialog.FindName("NameBox");
                    Require(name.IsKeyboardFocusWithin, "New name did not receive focus.");
                    name.Text = "Robin North";
                    Click((Button)dialog.FindName("SaveAlias"));
                    var editor = (AuthorAliasEditorViewModel)dialog.DataContext;
                    await UntilAsync(() => !editor.Saving && editor.Error == LocalizedStrings.Current["AliasExistingName"]);
                    Require(vm.Aliases.Count == 1, "Invalid name changed the existing group.");
                    name.Text = "Winter A.";
                    Click((Button)dialog.FindName("SaveAlias"));
                });
                Require(vm.Aliases.Count == 2 && !open.IsEnabled && edit.IsEnabled, "Loose name actions incorrect.");
                await EditAsync(edit, dialog =>
                {
                    ((ComboBox)dialog.FindName("KindBox")).SelectedIndex = 2;
                    Click((Button)dialog.FindName("SaveAlias"));
                    return Task.CompletedTask;
                });
                Require(vm.Aliases.Any(a => a.Link.Kind == AuthorAliasKind.Spelling), "Kind change missing.");
                ((TextBox)window.FindName("SearchBox")).Text = "Winter A.";
                await UntilAsync(() => vm.Authors.Count == 1 && vm.Authors[0].MatchedAlias == "Winter A.");
                foreach (var theme in new[] { "Light", "Dark" })
                {
                    SetTheme(theme);
                    await ToggleBooksAsync(true);
                    window.UpdateLayout();
                    ((ScrollViewer)window.FindName("ProfileScrollViewer")).ScrollToEnd();
                    await IdleAsync();
                    Capture(window, "linked-books-" + theme);
                    await ToggleBooksAsync(false);
                }
                Console.WriteLine("PASS: linked books switch by Space in both themes, keep drafts and reset on profile change.");
                Console.WriteLine("PASS: author aliases support both entry modes, cancel, search, type changes, two-way navigation and keyboard focus.");
            }
            finally { window.Close(); SetTheme("Light"); }
        }
        finally
        {
            using var connection = new Microsoft.Data.Sqlite.SqliteConnection(
                new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = Path.Combine(dir.FullName, "library.db") }.ToString());
            Microsoft.Data.Sqlite.SqliteConnection.ClearPool(connection);
            dir.Delete(true);
        }
    }

    private static void SetTheme(string name) =>
        System.Windows.Application.Current.Resources.MergedDictionaries[0] = new ResourceDictionary
        { Source = new Uri($"pack://application:,,,/Saga;component/Resources/Styles/Themes/{name}Theme.xaml") };

    private static void Capture(Window window, string name)
    {
        if (Environment.GetEnvironmentVariable("SAGA_WPF_CAPTURE_ALIASES") is not { Length: > 0 } dir) return;
        window.UpdateLayout();
        var bitmap = new RenderTargetBitmap((int)window.ActualWidth, (int)window.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(window);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(Path.Combine(dir, name + ".png"));
        encoder.Save(file);
    }

    private static void Click(Button button)
    {
        Require(button.IsEnabled && button.IsVisible, $"Unavailable button {button.Name}");
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
    private static Task IdleAsync() => Dispatcher.CurrentDispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle).Task;
    private static async Task UntilAsync(Func<bool> ready)
    {
        var end = DateTime.UtcNow.AddSeconds(10);
        while (!ready())
        {
            if (DateTime.UtcNow > end) throw new TimeoutException("Alias operation timed out.");
            await Task.Delay(20);
        }
        await IdleAsync();
    }
    private static void Require(bool ok, string error) { if (!ok) throw new InvalidOperationException(error); }
}
