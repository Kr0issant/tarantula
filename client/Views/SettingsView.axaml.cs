using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using client.ViewModels;

namespace client.Views;

public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        InitializeComponent();
    }

    private void OnHotkeyBoxGotFocus(object? sender, RoutedEventArgs e)
    {
        if (sender is TextBox tb)
        {
            tb.Watermark = "Press shortcut keys...";
        }
    }

    private void OnHotkeyBoxLostFocus(object? sender, RoutedEventArgs e)
    {
        if (sender is TextBox tb)
        {
            tb.Watermark = "Click and press shortcut...";
        }
    }

    private void OnCopyHotkeyKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is SettingsViewModel vm && TryFormatHotkey(e, out var shortcut))
        {
            vm.CopyHotkey = shortcut;
            e.Handled = true;
        }
    }

    private void OnPasteHotkeyKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is SettingsViewModel vm && TryFormatHotkey(e, out var shortcut))
        {
            vm.PasteHotkey = shortcut;
            e.Handled = true;
        }
    }

    private void OnClearCopyHotkey(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm)
            vm.CopyHotkey = string.Empty;
    }

    private void OnClearPasteHotkey(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm)
            vm.PasteHotkey = string.Empty;
    }

    private async void OnBrowseTempFolderClick(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null || DataContext is not SettingsViewModel vm)
            return;

        var folders = await topLevel.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Select Local Temp Folder",
            AllowMultiple = false
        });

        if (folders.Count > 0)
        {
            var path = folders[0].TryGetLocalPath();
            if (!string.IsNullOrEmpty(path))
            {
                vm.LocalTempFolder = path;
            }
        }
    }

    private static bool TryFormatHotkey(KeyEventArgs e, out string shortcut)
    {
        shortcut = string.Empty;

        if (e.Key is Key.LeftCtrl or Key.RightCtrl
            or Key.LeftShift or Key.RightShift
            or Key.LeftAlt or Key.RightAlt
            or Key.LWin or Key.RWin
            or Key.None)
        {
            return false;
        }

        var parts = new List<string>();
        if (e.KeyModifiers.HasFlag(KeyModifiers.Control)) parts.Add("Ctrl");
        if (e.KeyModifiers.HasFlag(KeyModifiers.Shift)) parts.Add("Shift");
        if (e.KeyModifiers.HasFlag(KeyModifiers.Alt)) parts.Add("Alt");
        if (e.KeyModifiers.HasFlag(KeyModifiers.Meta)) parts.Add("Win");

        parts.Add(e.Key.ToString());
        shortcut = string.Join("+", parts);
        return true;
    }
}
