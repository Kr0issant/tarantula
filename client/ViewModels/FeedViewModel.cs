using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using client.Models;
using client.Services;

namespace client.ViewModels;

public partial class FeedViewModel : ObservableObject
{
    private readonly SignalRService _signalRService;
    private readonly FileTransferService _fileTransferService;
    private readonly AppSettings _settings;

    [ObservableProperty]
    private string _textInput = string.Empty;

    [ObservableProperty]
    private string? _infoMessage;

    public ObservableCollection<ClipboardItem> HistoryItems { get; } = [];
    public ObservableCollection<PendingUploadFile> StagedFiles { get; } = [];

    public bool HasStagedFiles => StagedFiles.Count > 0;

    public FeedViewModel(
        SignalRService signalRService,
        FileTransferService fileTransferService,
        AppSettings settings)
    {
        _signalRService = signalRService;
        _fileTransferService = fileTransferService;
        _settings = settings;

        _signalRService.ClipboardUpdated += entries =>
        {
            Dispatcher.UIThread.Post(() =>
            {
                var localFiles = HistoryItems.Where(i => i.IsFile).ToList();
                HistoryItems.Clear();

                foreach (var entry in entries.OrderByDescending(e => e.CreatedAt))
                {
                    HistoryItems.Add(new ClipboardItem
                    {
                        Kind = FeedItemKind.Text,
                        TextContent = entry.Text,
                        SenderNickname = entry.SenderNickname,
                        Timestamp = new DateTimeOffset(DateTime.SpecifyKind(entry.CreatedAt, DateTimeKind.Utc))
                    });
                }

                foreach (var file in localFiles)
                {
                    HistoryItems.Add(file);
                }
            });
        };
    }

    [RelayCommand]
    private async Task SendTextAsync()
    {
        if (string.IsNullOrWhiteSpace(TextInput))
            return;

        var text = TextInput.Trim();
        InfoMessage = null;

        await _signalRService.SendTextAsync(_settings.DeviceId ?? string.Empty, text);

        TextInput = string.Empty;
    }

    public void AddStagedFile(string localPath)
    {
        if (StagedFiles.Any(f => string.Equals(f.LocalPath, localPath, StringComparison.OrdinalIgnoreCase)))
            return;

        StagedFiles.Add(new PendingUploadFile(localPath, keepPermanently: false));
        OnPropertyChanged(nameof(HasStagedFiles));
        InfoMessage = null;
    }

    [RelayCommand]
    private void RemoveStagedFile(PendingUploadFile file)
    {
        StagedFiles.Remove(file);
        OnPropertyChanged(nameof(HasStagedFiles));
    }

    [RelayCommand]
    private async Task UploadStagedFilesAsync()
    {
        if (StagedFiles.Count == 0)
            return;

        foreach (var file in StagedFiles.ToList())
        {
            AddHistoryItem(new ClipboardItem
            {
                Kind = FeedItemKind.ZoneAFile,
                FileName = file.FileName,
                FileSizeBytes = file.SizeBytes,
                LocalFilePath = file.LocalPath,
                SenderNickname = _settings.DeviceNickname,
                FileStatus = file.KeepPermanently ? "Permanent (pending server)" : "Temp (pending server)",
                Timestamp = DateTimeOffset.Now
            });
        }

        StagedFiles.Clear();
        OnPropertyChanged(nameof(HasStagedFiles));
        await Task.CompletedTask;
    }

    private void AddHistoryItem(ClipboardItem item)
    {
        HistoryItems.Insert(0, item);
        while (HistoryItems.Count > 20)
        {
            HistoryItems.RemoveAt(HistoryItems.Count - 1);
        }
    }
}
