using System.Collections.ObjectModel;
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
    private readonly FileTransferService _fileTransferService;
    private readonly AppSettings _settings;

    private readonly List<FileMetadata> _allFiles = [];

    [ObservableProperty]
    private FileFilterMode _filterMode = FileFilterMode.All;

    public ObservableCollection<FileMetadata> FilteredFiles { get; } = [];

    public FilesViewModel(FileTransferService fileTransferService, AppSettings settings)
    {
        _fileTransferService = fileTransferService;
        _settings = settings;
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
