using System.Collections.ObjectModel;
using System.IO;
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
    private readonly TransfersViewModel _transfersViewModel;
    private readonly ToastService _toastService;
    private readonly IPlatformService _platformService;
    private readonly AppSettings _settings;

    [ObservableProperty]
    private string _textInput = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UploadButtonText))]
    private bool _isUploading;

    public ObservableCollection<ClipboardItem> HistoryItems { get; } = [];
    public ObservableCollection<PendingUploadFile> StagedFiles { get; } = [];

    public event Action<string>? RemoteFileForClipboard;
    public event Action<ServerFileMetadata>? FileUploaded;
    public event Action<string>? LocalTextCopied;

    public bool HasStagedFiles => StagedFiles.Count > 0;
    public bool HasNoHistory => HistoryItems.Count == 0;
    public string UploadButtonText => IsUploading ? "Uploading..." : "Upload Staged Files";

    public FeedViewModel(
        SignalRService signalRService,
        FileTransferService fileTransferService,
        TransfersViewModel transfersViewModel,
        ToastService toastService,
        IPlatformService platformService,
        AppSettings settings)
    {
        _signalRService = signalRService;
        _fileTransferService = fileTransferService;
        _transfersViewModel = transfersViewModel;
        _toastService = toastService;
        _platformService = platformService;
        _settings = settings;

        HistoryItems.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasNoHistory));
        StagedFiles.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasStagedFiles));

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
        if (!await _signalRService.SendTextAsync(text))
            return;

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

        if (!await _signalRService.SendTextAsync(text))
            return;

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
        if (string.IsNullOrWhiteSpace(localPath) || !File.Exists(localPath))
            return;

        if (StagedFiles.Any(f => string.Equals(f.LocalPath, localPath, StringComparison.OrdinalIgnoreCase)))
            return;

        StagedFiles.Add(new PendingUploadFile(localPath, keepPermanently: false));
        OnPropertyChanged(nameof(HasStagedFiles));
    }

    [RelayCommand]
    private void RemoveStagedFile(PendingUploadFile file)
    {
        StagedFiles.Remove(file);
        OnPropertyChanged(nameof(HasStagedFiles));
    }

    [RelayCommand]
    private void ToggleExpand(ClipboardItem item)
    {
        item.IsExpanded = !item.IsExpanded;
    }

    [RelayCommand]
    private void OpenItemFolder(ClipboardItem item)
    {
        _platformService.OpenFolder(item.LocalFilePath);
    }

    public void NotifyCopied(string label, string? copiedText = null)
    {
        if (!string.IsNullOrEmpty(copiedText))
        {
            LocalTextCopied?.Invoke(copiedText);
        }
        _toastService.Show($"Copied {label} to clipboard", ToastKind.Success, 1800);
    }

    [RelayCommand]
    private async Task UploadStagedFilesAsync()
    {
        if (StagedFiles.Count == 0 || IsUploading)
            return;

        IsUploading = true;
        var uploadedCount = 0;

        try
        {
            foreach (var file in StagedFiles.ToList())
            {
                TransferItem? transfer = null;
                IProgress<TransferProgress>? progress = null;
                var ct = CancellationToken.None;

                if (!file.IsQuickie)
                {
                    transfer = _transfersViewModel.CreateTransfer(
                        file.FileName,
                        TransferDirection.Upload,
                        file.SizeBytes,
                        file.LocalPath);
                    progress = _transfersViewModel.CreateProgressReporter(transfer);
                    ct = transfer.CancellationSource.Token;
                }

                try
                {
                    var uploaded = await _fileTransferService.UploadFileAsync(
                        _settings.HubUrl,
                        file.LocalPath,
                        file.KeepPermanently,
                        file.IsQuickie,
                        _settings.DeviceNickname,
                        progress,
                        ct,
                        _signalRService.ConnectionId);

                    if (transfer is not null)
                        _transfersViewModel.CompleteTransfer(transfer, TransferStatus.Completed);

                    if (uploaded is not null)
                    {
                        FileUploaded?.Invoke(uploaded);

                        if (uploaded.IsQuickie)
                        {
                            AddHistoryItem(new ClipboardItem
                            {
                                Id = uploaded.Id,
                                Kind = FeedItemKind.ZoneAFile,
                                FileName = uploaded.FileName,
                                FileSizeBytes = uploaded.SizeBytes,
                                LocalFilePath = file.LocalPath,
                                SenderNickname = uploaded.SenderNickname,
                                FileStatus = "Uploaded",
                                Timestamp = new DateTimeOffset(DateTime.SpecifyKind(uploaded.UploadedAt, DateTimeKind.Utc))
                            });
                        }
                    }

                    StagedFiles.Remove(file);
                    uploadedCount++;
                }
                catch (OperationCanceledException)
                {
                    if (transfer is not null)
                        _transfersViewModel.CompleteTransfer(transfer, TransferStatus.Cancelled);
                }
                catch (Exception ex)
                {
                    if (transfer is not null)
                        _transfersViewModel.CompleteTransfer(transfer, TransferStatus.Failed);
                    _toastService.Show($"Upload failed for '{file.FileName}': {ex.Message}", ToastKind.Error);
                }
            }

            if (uploadedCount > 0)
            {
                _toastService.Show($"Uploaded {uploadedCount} file(s)", ToastKind.Success, 2200);
            }
        }
        finally
        {
            IsUploading = false;
            OnPropertyChanged(nameof(HasStagedFiles));
        }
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

                EnforceLocalTempLimit();
            });
        }
        catch (Exception ex)
        {
            Dispatcher.UIThread.Post(() => _toastService.Show($"Auto-download failed for '{metadata.FileName}': {ex.Message}", ToastKind.Error));
        }
    }

    private void EnforceLocalTempLimit()
    {
        try
        {
            if (!Directory.Exists(_settings.LocalTempFolder))
                return;

            var limit = Math.Max(1, _settings.MaxZoneAFiles);
            var files = new DirectoryInfo(_settings.LocalTempFolder)
                .GetFiles()
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .Skip(limit);

            foreach (var oldFile in files)
            {
                try { oldFile.Delete(); } catch { /* ignore locked files */ }
            }
        }
        catch
        {
            // Ignore temp folder enumeration errors.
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
