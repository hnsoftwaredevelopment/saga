using System.Windows;
using System.Windows.Controls;
using EbookManager.Presentation.ViewModels;

namespace EbookManager.App.Views;

public partial class AuthorAliasWindow : Window
{
    private readonly AuthorManagementViewModel manager;
    private readonly AuthorAliasEditorViewModel editor;

    public AuthorAliasWindow(AuthorManagementViewModel manager, AuthorAliasEditorViewModel editor)
    {
        this.manager = manager;
        this.editor = editor;
        InitializeComponent();
        DataContext = editor;
        Loaded += async (_, _) =>
        {
            if (editor.Adding)
            {
                Query.Focus();
                await editor.SearchAsync(Query.Text);
            }
            else if (editor.Loose) NameBox.Focus();
            else KindBox.Focus();
        };
        Closing += (_, args) => args.Cancel = editor.Saving;
    }

    private void ExistingChecked(object sender, RoutedEventArgs e)
    {
        if (IsLoaded) Dispatcher.InvokeAsync(() => Query.Focus());
    }

    private void LooseChecked(object sender, RoutedEventArgs e)
    {
        if (IsLoaded) Dispatcher.InvokeAsync(() => NameBox.Focus());
    }

    private async void QueryChanged(object sender, TextChangedEventArgs e)
    {
        if (IsLoaded) await editor.SearchAsync(Query.Text);
    }

    private async void MoreClicked(object sender, RoutedEventArgs e) => await editor.SearchAsync(Query.Text, true);

    private async void SaveClicked(object sender, RoutedEventArgs e)
    {
        if (!editor.CanSave) return;
        editor.Saving = true;
        var saved = await manager.ChangeAliasAsync(editor.Change);
        editor.Saving = false;
        if (saved) DialogResult = true;
        else
        {
            editor.Error = manager.StatusMessage;
            if (editor.Loose) NameBox.Focus();
            else KindBox.Focus();
        }
    }
}
