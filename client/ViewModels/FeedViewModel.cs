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

    public event Action<string>? RemoteFileForClipboard;

    public bool HasStagedFiles => StagedFiles.Count > 0;

    public FeedViewModel(
        SignalRService signalRService,
        FileTransferService fileTransferService,
        AppSettings settings)
    {
        _signalRService = signalRService;
        _fileTransferService = fileTransferService;
        _settings = settings;

        _signalRService.ClipboardHistoryReceived += entries =>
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

        _signalRService.TextReceived += entry =>
        {
            Dispatcher.UIThread.Post(() =>
            {
                AddHistoryItem(new ClipboardItem
                {
                    Kind = FeedItemKind.Text,
                    TextContent = entry.Text,
                    SenderNickname = entry.SenderNickname,
                    Timestamp = new DateTimeOffset(DateTime.SpecifyKind(entry.CreatedAt, DateTimeKind.Utc))
                });
            });
        };

        _signalRService.FileMetadataReceived += metadata =>
        {
            if (metadata.IsQuickie)
            {
                _ = HandleIncomingQuickieAsync(metadata);
            }
        };
    }

    [RelayCommand]
    private async Task SendTextAsync()
    {
        if (string.IsNullOrWhiteSpace(TextInput))
            return;

        var text = TextInput.Trim();
        InfoMessage = null;

        await _signalRService.SendTextAsync(text);

        AddHistoryItem(new ClipboardItem
        {
            Kind = FeedItemKind.Text,
            TextContent = text,
            SenderNickname = _settings.DeviceNickname,
            Timestamp = DateTimeOffset.Now
        });

        TextInput = string.Empty;
    }

    public async Task SyncFromClipboardAsync(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return;

        await _signalRService.SendTextAsync(text);

        AddHistoryItem(new ClipboardItem
        {
            Kind = FeedItemKind.Text,
            TextContent = text,
            SenderNickname = _settings.DeviceNickname,
            Timestamp = DateTimeOffset.Now
        });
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

        InfoMessage = null;

        foreach (var file in StagedFiles.ToList())
        {
            try
            {
                var isQuickie = file.IsQuickie;
                await _fileTransferService.UploadFileAsync(
                    _settings.HubUrl,
                    file.LocalPath,
                    file.KeepPermanently,
                    isQuickie,
                    _settings.DeviceNickname);

                StagedFiles.Remove(file);
            }
            catch (Exception ex)
            {
                InfoMessage = $"Upload failed for '{file.FileName}': {ex.Message}";
            }
        }

        OnPropertyChanged(nameof(HasStagedFiles));
    }

    private async Task HandleIncomingQuickieAsync(ServerFileMetadata metadata)
    {
        try
        {
            var localPath = await _fileTransferService.DownloadFileAsync(
                _settings.HubUrl,
                metadata.Id,
                metadata.FileName,
                _settings.LocalTempFolder);

            Dispatcher.UIThread.Post(() =>
            {
                AddHistoryItem(new ClipboardItem
                {
                    Id = metadata.Id,
                    Kind = FeedItemKind.ZoneAFile,
                    FileName = metadata.FileName,
                    FileSizeBytes = metadata.SizeBytes,
                    LocalFilePath = localPath,
                    SenderNickname = metadata.SenderNickname,
                    FileStatus = "Auto-downloaded",
                    Timestamp = new DateTimeOffset(DateTime.SpecifyKind(metadata.UploadedAt, DateTimeKind.Utc))
                });

                if (_settings.AutoSyncHubClipboard)
                {
                    RemoteFileForClipboard?.Invoke(localPath);
                }
            });
        }
        catch (Exception ex)
        {
            Dispatcher.UIThread.Post(() => InfoMessage = $"Auto-download failed for '{metadata.FileName}': {ex.Message}");
        }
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
