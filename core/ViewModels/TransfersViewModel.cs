using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using client.Models;
using client.Services;

namespace client.ViewModels;

public partial class TransfersViewModel : ObservableObject
{
    private readonly IPlatformService _platformService;

    public ObservableCollection<TransferItem> Transfers { get; } = [];

    public bool HasNoTransfers => Transfers.Count == 0;
    public bool HasCompletedTransfers => Transfers.Any(t => !t.IsInProgress);

    public TransfersViewModel(IPlatformService platformService)
    {
        _platformService = platformService;
        Transfers.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasNoTransfers));
            OnPropertyChanged(nameof(HasCompletedTransfers));
        };
    }

    public TransferItem CreateTransfer(string fileName, TransferDirection direction, long totalBytes, string? localPath = null)
    {
        var item = new TransferItem(fileName, direction, totalBytes, localPath);
        Dispatcher.UIThread.Post(() => Transfers.Insert(0, item));
        return item;
    }

    public IProgress<TransferProgress> CreateProgressReporter(TransferItem item)
    {
        var sw = Stopwatch.StartNew();
        long lastReportMs = -200;
        long lastBytes = 0;
        double smoothedBps = 0;

        return new Progress<TransferProgress>(p =>
        {
            var elapsedMs = sw.ElapsedMilliseconds;
            var isDone = p.TotalBytes > 0 && p.BytesTransferred >= p.TotalBytes;

            if (!isDone && elapsedMs - lastReportMs < 150)
                return;

            var deltaSec = (elapsedMs - lastReportMs) / 1000.0;
            if (deltaSec > 0.05)
            {
                var instantBps = (p.BytesTransferred - lastBytes) / deltaSec;
                smoothedBps = smoothedBps <= 0 ? instantBps : (smoothedBps * 0.7 + instantBps * 0.3);
            }

            lastReportMs = elapsedMs;
            lastBytes = p.BytesTransferred;

            var speedText = smoothedBps > 0 ? $"{TransferItem.FormatBytes((long)smoothedBps)}/s" : "--";
            var etaText = "--";
            if (smoothedBps > 0 && p.TotalBytes > 0)
            {
                var remainingSec = Math.Max(0, (p.TotalBytes - p.BytesTransferred) / smoothedBps);
                var eta = TimeSpan.FromSeconds(remainingSec);
                etaText = eta.TotalHours >= 1
                    ? eta.ToString(@"hh\:mm\:ss")
                    : eta.ToString(@"mm\:ss");
            }

            Dispatcher.UIThread.Post(() =>
            {
                if (p.TotalBytes > 0 && item.TotalBytes != p.TotalBytes)
                    item.TotalBytes = p.TotalBytes;
                item.BytesTransferred = p.BytesTransferred;
                item.SpeedText = speedText;
                item.EtaText = etaText;
            });
        });
    }

    public void CompleteTransfer(TransferItem item, TransferStatus status, string? localPath = null)
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (localPath is not null)
                item.LocalPath = localPath;

            if (status == TransferStatus.Completed && item.TotalBytes > 0)
                item.BytesTransferred = item.TotalBytes;

            item.Status = status;
            item.SpeedText = status == TransferStatus.Completed ? "Done" : item.StatusLabel;
            item.EtaText = status == TransferStatus.Completed ? "00:00" : "--";
            item.DisposeCancellationSource();
            OnPropertyChanged(nameof(HasCompletedTransfers));
        });
    }

    [RelayCommand]
    private void CancelTransfer(TransferItem item)
    {
        if (item.IsInProgress)
        {
            item.Cancel();
        }
    }

    [RelayCommand]
    private void OpenFolder(TransferItem item)
    {
        _platformService.OpenFolder(item.LocalPath);
    }

    [RelayCommand]
    private void ClearCompleted()
    {
        foreach (var item in Transfers.Where(t => !t.IsInProgress).ToList())
        {
            item.DisposeCancellationSource();
            Transfers.Remove(item);
        }
        OnPropertyChanged(nameof(HasCompletedTransfers));
    }
}
