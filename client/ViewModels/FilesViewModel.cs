using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using client.Models;
using client.Services;

namespace client.ViewModels;

public enum FileFilterMode
{
    All,
    TempZoneB,
    Permanent
}

public partial class FilesViewModel : ObservableObject
{
    private readonly SignalRService _signalRService;
    private readonly FileTransferService _fileTransferService;
    private readonly AppSettings _settings;

    private readonly List<FileMetadata> _allFiles = [];

    [ObservableProperty]
    private FileFilterMode _filterMode = FileFilterMode.All;

    [ObservableProperty]
    private string? _statusMessage;

    public ObservableCollection<FileMetadata> FilteredFiles { get; } = [];

    public FilesViewModel(
        SignalRService signalRService,
        FileTransferService fileTransferService,
        AppSettings settings)
    {
        _signalRService = signalRService;
        _fileTransferService = fileTransferService;
        _settings = settings;

        _signalRService.FileMetadataReceived += metadata =>
            Dispatcher.UIThread.Post(() => UpsertFile(metadata));

        _signalRService.StatusChanged += status =>
        {
            if (status == ConnectionStatus.Connected)
            {
                _ = LoadFilesAsync();
            }
        };
    }

    [RelayCommand]
    private void SetFilter(string mode)
    {
        FilterMode = mode switch
        {
            "Temp" => FileFilterMode.TempZoneB,
            "Permanent" => FileFilterMode.Permanent,
            _ => FileFilterMode.All
        };
        ApplyFilter();
    }

    [RelayCommand]
    private async Task DownloadFileAsync(FileMetadata file)
    {
        try
        {
            StatusMessage = $"Downloading '{file.FileName}'...";
            var targetFolder = file.IsPermanent
                ? _settings.LocalPermanentFolder
                : _settings.LocalTempFolder;

            var savedPath = await _fileTransferService.DownloadFileAsync(
                _settings.HubUrl,
                file.Id,
                file.FileName,
                targetFolder);

            file.IsDownloaded = true;
            file.LocalPath = savedPath;
            StatusMessage = $"Saved to {savedPath}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Download failed: {ex.Message}";
        }
    }

    private async Task LoadFilesAsync()
    {
        try
        {
            var response = await _fileTransferService.GetFilesAsync(_settings.HubUrl, page: 1, pageSize: 50);
            if (response?.Items is null)
                return;

            Dispatcher.UIThread.Post(() =>
            {
                _allFiles.Clear();
                foreach (var item in response.Items)
                {
                    _allFiles.Add(ToModel(item));
                }
                ApplyFilter();
            });
        }
        catch (Exception ex)
        {
            Dispatcher.UIThread.Post(() => StatusMessage = $"Could not load files: {ex.Message}");
        }
    }

    private void UpsertFile(ServerFileMetadata metadata)
    {
        var existing = _allFiles.FirstOrDefault(f => f.Id == metadata.Id);
        if (existing is not null)
        {
            _allFiles.Remove(existing);
        }

        _allFiles.Insert(0, ToModel(metadata));
        ApplyFilter();
    }

    private static FileMetadata ToModel(ServerFileMetadata m) => new()
    {
        Id = m.Id,
        FileName = m.FileName,
        SizeBytes = m.SizeBytes,
        SenderNickname = m.SenderNickname,
        UploadedAt = new DateTimeOffset(DateTime.SpecifyKind(m.UploadedAt, DateTimeKind.Utc)),
        StorageKind = m.IsPermanent ? FileStorageKind.Permanent : FileStorageKind.TempZoneB
    };

    private void ApplyFilter()
    {
        FilteredFiles.Clear();
        var query = FilterMode switch
        {
            FileFilterMode.TempZoneB => _allFiles.Where(f => f.StorageKind == FileStorageKind.TempZoneB),
            FileFilterMode.Permanent => _allFiles.Where(f => f.StorageKind == FileStorageKind.Permanent),
            _ => _allFiles
        };

        foreach (var item in query)
        {
            FilteredFiles.Add(item);
        }
    }
}
