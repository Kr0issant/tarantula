using System.Collections.ObjectModel;
using Avalonia.Threading;

namespace client.Services;

public enum ToastKind
{
    Info,
    Success,
    Error
}

public record ToastItem(string Id, string Message, ToastKind Kind);

public class ToastService
{
    public ObservableCollection<ToastItem> Toasts { get; } = [];

    public void Show(string message, ToastKind kind = ToastKind.Info, int durationMs = 3200)
    {
        var item = new ToastItem(Guid.NewGuid().ToString("N"), message, kind);

        Dispatcher.UIThread.Post(() =>
        {
            Toasts.Add(item);
            while (Toasts.Count > 3)
            {
                Toasts.RemoveAt(0);
            }
        });

        _ = Task.Run(async () =>
        {
            await Task.Delay(durationMs);
            Dispatcher.UIThread.Post(() => Toasts.Remove(item));
        });
    }
}
