using System.Collections.ObjectModel;
using System.IO;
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
    private const int PageSize = 20;

    private readonly SignalRService _signalRService;
    private readonly FileTransferService _fileTransferService;
    private readonly TransfersViewModel _transfersViewModel;
    private readonly ToastService _toastService;
    private readonly IPlatformService _platformService;
    private readonly AppSettings _settings;

    private readonly List<FileMetadata> _allFiles = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFilterAll))]
    [NotifyPropertyChangedFor(nameof(IsFilterTemp))]
    [NotifyPropertyChangedFor(nameof(IsFilterPermanent))]
    private FileFilterMode _filterMode = FileFilterMode.All;

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageInfoText))]
    [NotifyPropertyChangedFor(nameof(HasPrevPage))]
    [NotifyPropertyChangedFor(nameof(HasNextPage))]
    private int _currentPage = 1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageInfoText))]
    [NotifyPropertyChangedFor(nameof(HasNextPage))]
    private int _totalCount;

    public bool IsFilterAll => FilterMode == FileFilterMode.All;
    public bool IsFilterTemp => FilterMode == FileFilterMode.TempZoneB;
    public bool IsFilterPermanent => FilterMode == FileFilterMode.Permanent;
    public bool HasNoFiles => FilteredFiles.Count == 0;
    public bool HasPrevPage => CurrentPage > 1;
    public bool HasNextPage => CurrentPage * PageSize < TotalCount;
    public string PageInfoText => TotalCount == 0 ? "0 files" : $"Page {CurrentPage} ({TotalCount} total)";

    public ObservableCollection<FileMetadata> FilteredFiles { get; } = [];

    public FilesViewModel(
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

        FilteredFiles.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasNoFiles));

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

    partial void OnSearchQueryChanged(string value)
    {
        ApplyFilter();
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
    private async Task RefreshAsync()
    {
        await LoadFilesAsync();
    }

    [RelayCommand]
    private async Task PrevPageAsync()
    {
        if (HasPrevPage)
        {
            CurrentPage--;
            await LoadFilesAsync();
        }
    }

    [RelayCommand]
    private async Task NextPageAsync()
    {
        if (HasNextPage)
        {
            CurrentPage++;
            await LoadFilesAsync();
        }
    }

    [RelayCommand]
    private async Task DownloadFileAsync(FileMetadata file)
    {
        if (file.IsDownloading)
            return;

        var transfer = _transfersViewModel.CreateTransfer(
            file.FileName,
            TransferDirection.Download,
            file.SizeBytes);
        var progress = _transfersViewModel.CreateProgressReporter(transfer);

        try
        {
            file.IsDownloading = true;
            var savedPath = await _fileTransferService.DownloadFileAsync(
                _settings.HubUrl,
                file.Id,
                file.FileName,
                _settings.LocalPermanentFolder,
                progress,
                transfer.CancellationSource.Token);

            file.LocalPath = savedPath;
            file.IsDownloaded = true;
            _transfersViewModel.CompleteTransfer(transfer, TransferStatus.Completed, savedPath);
            _toastService.Show($"Saved '{file.FileName}'", ToastKind.Success, 2500);
        }
        catch (OperationCanceledException)
        {
            _transfersViewModel.CompleteTransfer(transfer, TransferStatus.Cancelled);
        }
        catch (Exception ex)
        {
            _transfersViewModel.CompleteTransfer(transfer, TransferStatus.Failed);
            _toastService.Show($"Download failed: {ex.Message}", ToastKind.Error);
        }
        finally
        {
            file.IsDownloading = false;
        }
    }

    [RelayCommand]
    private void OpenFileFolder(FileMetadata file)
    {
        _platformService.OpenFolder(file.LocalPath);
    }

    private async Task LoadFilesAsync()
    {
        try
        {
            var response = await _fileTransferService.GetFilesAsync(_settings.HubUrl, page: CurrentPage, pageSize: PageSize);
            if (response?.Items is null)
                return;

            Dispatcher.UIThread.Post(() =>
            {
                TotalCount = response.TotalCount;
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
            Dispatcher.UIThread.Post(() => _toastService.Show($"Could not load files: {ex.Message}", ToastKind.Error));
        }
    }

    public void UpsertLocalUpload(ServerFileMetadata metadata)
    {
        Dispatcher.UIThread.Post(() => UpsertFile(metadata));
    }

    private void UpsertFile(ServerFileMetadata metadata)
    {
        var existing = _allFiles.FirstOrDefault(f =>
            f.Id == metadata.Id ||
            string.Equals(f.FileName, metadata.FileName, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            _allFiles.Remove(existing);
        }
        else
        {
            TotalCount++;
        }

        _allFiles.Insert(0, ToModel(metadata));
        ApplyFilter();
    }

    private FileMetadata ToModel(ServerFileMetadata m)
    {
        var expectedPath = Path.Combine(_settings.LocalPermanentFolder, m.FileName);
        var exists = File.Exists(expectedPath);

        return new FileMetadata
        {
            Id = m.Id,
            FileName = m.FileName,
            SizeBytes = m.SizeBytes,
            SenderNickname = m.SenderNickname,
            UploadedAt = new DateTimeOffset(DateTime.SpecifyKind(m.UploadedAt, DateTimeKind.Utc)),
            StorageKind = m.IsPermanent ? FileStorageKind.Permanent : FileStorageKind.TempZoneB,
            IsDownloaded = exists,
            LocalPath = exists ? expectedPath : null
        };
    }

    private void ApplyFilter()
    {
        FilteredFiles.Clear();
        IEnumerable<FileMetadata> query = FilterMode switch
        {
            FileFilterMode.TempZoneB => _allFiles.Where(f => f.StorageKind == FileStorageKind.TempZoneB),
            FileFilterMode.Permanent => _allFiles.Where(f => f.StorageKind == FileStorageKind.Permanent),
            _ => _allFiles
        };

        if (!string.IsNullOrWhiteSpace(SearchQuery))
        {
            var q = SearchQuery.Trim();
            query = query.Where(f =>
                f.FileName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                f.SenderNickname.Contains(q, StringComparison.OrdinalIgnoreCase));
        }

        foreach (var item in query)
        {
            FilteredFiles.Add(item);
        }
    }
}
