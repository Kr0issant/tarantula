using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using client.ViewModels;

namespace client.Views;

public partial class FilesView : UserControl
{
    public FilesView()
    {
        InitializeComponent();
        AddHandler(DragDrop.DragOverEvent, OnDragOver);
        AddHandler(DragDrop.DragLeaveEvent, OnDragLeave);
        AddHandler(DragDrop.DropEvent, OnDrop);
    }

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        var hasFiles = e.DataTransfer.Contains(DataFormat.File);
        e.DragEffects = hasFiles ? DragDropEffects.Copy : DragDropEffects.None;
        DropOverlay.IsVisible = hasFiles;
        e.Handled = true;
    }

    private void OnDragLeave(object? sender, DragEventArgs e)
    {
        DropOverlay.IsVisible = false;
    }

    private void OnDrop(object? sender, DragEventArgs e)
    {
        DropOverlay.IsVisible = false;

        if (TopLevel.GetTopLevel(this)?.DataContext is not MainWindowViewModel mainVm)
            return;

        var files = e.DataTransfer.TryGetFiles();
        if (files is null)
            return;

        var addedAny = false;
        foreach (var file in files)
        {
            var path = file.TryGetLocalPath();
            if (!string.IsNullOrEmpty(path))
            {
                mainVm.Feed.AddStagedFile(path);
                addedAny = true;
            }
        }

        if (addedAny)
        {
            mainVm.SelectedTabIndex = 0;
        }

        e.Handled = true;
    }
}
