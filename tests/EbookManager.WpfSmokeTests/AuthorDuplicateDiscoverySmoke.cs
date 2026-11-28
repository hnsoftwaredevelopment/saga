using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using EbookManager.App.Views;
using EbookManager.Application.Authors;
using EbookManager.Domain.Abstractions;
using EbookManager.Domain.Authors;
using EbookManager.Presentation.ViewModels;

namespace EbookManager.WpfSmokeTests;

internal static class AuthorDuplicateDiscoverySmoke
{
    public static async Task RunAsync()
    {
        var state = new AuthorMergeSmoke.Authors();
        using var manager = new AuthorManagementViewModel(state, state, Text, mergeService: state);
        var exclusions = new Exclusions();
        using var vm = new AuthorDuplicatesViewModel(manager.CreateDuplicateIndex(), Text, exclusions);
        var window = new AuthorDuplicatesWindow(vm, manager);
        try
        {
            window.Show(); window.Activate();
            await WaitAsync(() => !vm.IsWorking && vm.Candidates.Count == 1); await IdleAsync();
            var search = (TextBox)window.FindName("SearchBox");
            var grid = (DataGrid)window.FindName("CandidatesGrid");
            var compare = (Button)window.FindName("CompareButton");
            Require(!compare.IsEnabled && state.Merges == 0, "Duplicate detection must not select or merge authors automatically.");
            search.Focus(); search.Text = "absent";
            await WaitAsync(() => !vm.IsWorking && vm.Candidates.Count == 0); await IdleAsync();
            Require(search.IsKeyboardFocusWithin, "Filtering author suggestions stole search focus.");
            search.Text = "Nowee";
            await WaitAsync(() => !vm.IsWorking && vm.Candidates.Count == 1); await IdleAsync();
            grid.SelectedIndex = 0; await IdleAsync();
            Require(compare.IsEnabled && vm.Selected!.Reason == Text("AuthorDuplicatesInitials"), "Selected suggestion does not show an understandable reason or enable comparison.");
            var different = (Button)window.FindName("DifferentAuthorsButton");
            var ignored = (CheckBox)window.FindName("ShowIgnoredBox");
            var restore = (Button)window.FindName("RestoreAuthorsButton");
            search.Text = "absent";
            different.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitAsync(() => !vm.IsWorking && vm.Candidates.Count == 0); await IdleAsync();
            Require(vm.Query == search.Text, "Excluding a pair must apply search text entered before the debounce completed.");
            Require(exclusions.Pairs.Count == 1 && state.Merges == 0 && ignored.IsKeyboardFocusWithin, "Different authors must save a pair and focus the overview without merging.");
            search.Text = "Nowee";
            await WaitAsync(() => !vm.IsWorking && vm.Query == search.Text); await IdleAsync();
            await vm.ReloadAsync();
            Require(vm.Candidates.Count == 0, "A reload must retain the choice.");
            ignored.IsChecked = true; ignored.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
            await WaitAsync(() => !vm.IsWorking && vm.Candidates.Count == 1); await IdleAsync();
            grid.SelectedIndex = 0; await IdleAsync();
            Require(!compare.IsEnabled && restore.IsEnabled, "Ignored pairs should offer restore.");
            if (Environment.GetEnvironmentVariable("SAGA_WPF_CAPTURE_AUTHOR_EXCLUSIONS") is { Length: > 0 } capture)
            {
                Directory.CreateDirectory(capture);
                var dictionaries = System.Windows.Application.Current.Resources.MergedDictionaries;
                var original = dictionaries[0];
                try
                {
                    window.Width = window.MinWidth; window.Height = window.MinHeight;
                    foreach (var theme in new[] { "Light", "Dark" })
                    {
                        dictionaries[0] = new ResourceDictionary { Source = new Uri($"pack://application:,,,/Saga;component/Resources/Styles/Themes/{theme}Theme.xaml") };
                        window.UpdateLayout(); await IdleAsync();
                        Require(restore.TranslatePoint(new Point(), window).Y + restore.ActualHeight < window.ActualHeight, "Restore is outside minimum bounds.");
                        var bitmap = new RenderTargetBitmap((int)window.ActualWidth, (int)window.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                        bitmap.Render(window);
                        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
                        using var stream = File.Create(Path.Combine(capture, $"author-exclusions-{theme}.png")); encoder.Save(stream);
                    }
                }
                finally { dictionaries[0] = original; }
            }
            restore.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitAsync(() => !vm.IsWorking && vm.Candidates.Count == 0);
            ignored.IsChecked = false; ignored.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
            await WaitAsync(() => !vm.IsWorking && vm.Candidates.Count == 1); await IdleAsync();
            grid.SelectedIndex = 0; await IdleAsync();
            Require(exclusions.Pairs.Count == 0 && compare.IsEnabled, "Restored pair must be available for comparison again.");
            Console.WriteLine("PASS: different author pairs survive reload, show in the ignored overview and return to suggestions after restore.");
            if (Environment.GetEnvironmentVariable("SAGA_WPF_CAPTURE_AUTHOR_COMPARISON") is { Length: > 0 } directory)
                foreach (var theme in new[] { "Light", "Dark" })
                {
                    System.Windows.Application.Current.Resources.MergedDictionaries[0] = new ResourceDictionary
                    { Source = new Uri($"pack://application:,,,/Saga;component/Resources/Styles/Themes/{theme}Theme.xaml") };
                    window.UpdateLayout(); await IdleAsync();
                    var bitmap = new RenderTargetBitmap((int)window.ActualWidth, (int)window.ActualHeight, 96, 96, PixelFormats.Pbgra32); bitmap.Render(window);
                    var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
                    using var stream = File.Create(Path.Combine(directory, $"author-duplicates-{theme}.png")); encoder.Save(stream);
                }
            foreach (var confirm in new[] { false, true })
            {
                compare.Focus();
                var dialog = CompleteDialogAsync(confirm);
                compare.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                await dialog; await WaitAsync(() => !vm.IsWorking); await IdleAsync();
                if (!confirm) Require(state.Merges == 0 && vm.Selected is not null && compare.IsKeyboardFocusWithin, "Cancel changed authors or lost the suggestion/caller focus.");
            }
            Require(window.HasMerged && state.Merges == 1 && vm.Candidates.Count == 0 && !compare.IsEnabled,
                "Merged author pair was not removed from refreshed suggestions.");
            Require(manager.Name == "Johannes Nowee" && manager.TotalBooks == 2 && manager.ChangedBookIds.Count == 2 && vm.LastActionMessage.Length > 0,
                "Discovery merge did not retain the manager result and metadata reconciliation IDs.");
            Console.WriteLine("PASS: author duplicate discovery filters readonly suggestions, preserves cancel/focus and refreshes after explicit safe comparison/merge.");
        }
        finally
        {
            window.Close();
            System.Windows.Application.Current.Resources.MergedDictionaries[0] = new ResourceDictionary
            { Source = new Uri("pack://application:,,,/Saga;component/Resources/Styles/Themes/LightTheme.xaml") };
        }
    }
    private static string Text(string key) => EbookManager.App.Localization.LocalizedStrings.Current[key];
    private sealed class Exclusions : IAuthorExclusionRepository
    {
        public HashSet<AuthorExclusionPair> Pairs { get; } = [];
        public Task<IReadOnlyList<AuthorExclusionPair>> LoadExclusionsAsync(CancellationToken token) => Task.FromResult<IReadOnlyList<AuthorExclusionPair>>(Pairs.ToArray());
        public Task<bool> ExcludeAsync(AuthorExclusionPair pair, CancellationToken token) { Pairs.Add(pair); return Task.FromResult(true); }
        public Task RestoreAsync(AuthorExclusionPair pair, CancellationToken token) { Pairs.Remove(pair); return Task.CompletedTask; }
    }
    private static async Task CompleteDialogAsync(bool confirm)
    {
        await WaitAsync(() => System.Windows.Application.Current.Windows.OfType<AuthorMergeWindow>().Any(window => window.IsLoaded));
        var dialog = System.Windows.Application.Current.Windows.OfType<AuthorMergeWindow>().Single();
        try
        {
            var vm = (AuthorMergeDialogViewModel)dialog.DataContext;
            vm.Target = vm.Authors.Last(); await IdleAsync();
            Require(vm.CanMerge, "Suggested authors cannot use the existing merge dialog.");
            dialog.DialogResult = confirm;
        }
        finally { if (dialog.IsVisible) dialog.Close(); }
    }
    private static Task IdleAsync() => Dispatcher.CurrentDispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle).Task;
    private static async Task WaitAsync(Func<bool> complete)
    { var deadline = DateTime.UtcNow.AddSeconds(8); while (!complete()) { if (DateTime.UtcNow > deadline) throw new TimeoutException("Author discovery timed out."); await Task.Delay(10); } }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
