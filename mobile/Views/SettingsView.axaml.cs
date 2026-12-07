using Avalonia.Controls;
using Avalonia.Interactivity;
using client.ViewModels;
using mobile.Services;

namespace mobile.Views;

public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        InitializeComponent();
    }

    private void OnSaveClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm)
        {
            TarantulaForegroundService.SyncState(
                Android.App.Application.Context,
                vm.KeepConnectedInBackground,
                vm.ShowBackgroundNotification);
        }
    }
}
