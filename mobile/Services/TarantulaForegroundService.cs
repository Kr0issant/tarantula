using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using AndroidX.Core.App;

namespace mobile.Services;

[Service(Exported = false, ForegroundServiceType = ForegroundService.TypeDataSync)]
public class TarantulaForegroundService : Service
{
    public const string ExtraShowNotification = "show_notification";
    private const string ChannelDefaultId = "tarantula_bg_default";
    private const string ChannelSilentId = "tarantula_bg_silent";
    private const int NotificationId = 4101;

    public override IBinder? OnBind(Intent? intent) => null;

    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        var showNotification = intent?.GetBooleanExtra(ExtraShowNotification, true) ?? true;
        var channelId = EnsureChannel(showNotification);

        var launchIntent = PackageManager?.GetLaunchIntentForPackage(PackageName ?? string.Empty);
        var pendingIntent = launchIntent is not null
            ? PendingIntent.GetActivity(this, 0, launchIntent, PendingIntentFlags.Immutable)
            : null;

        var builder = new NotificationCompat.Builder(this, channelId);
        builder.SetContentTitle("Tarantula");
        builder.SetContentText("Connected to clipboard & file hub");
        builder.SetSmallIcon(Android.Resource.Drawable.StatNotifySync);
        builder.SetOngoing(true);
        builder.SetSilent(true);

        if (!showNotification)
        {
            builder.SetPriority((int)NotificationPriority.Min);
        }

        if (pendingIntent is not null)
        {
            builder.SetContentIntent(pendingIntent);
        }

        var notification = builder.Build();
        if (notification is null)
            return StartCommandResult.Sticky;

        if (OperatingSystem.IsAndroidVersionAtLeast(29))
        {
            StartForeground(NotificationId, notification, ForegroundService.TypeDataSync);
        }
        else
        {
            StartForeground(NotificationId, notification);
        }

        return StartCommandResult.Sticky;
    }

    private string EnsureChannel(bool showNotification)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(26))
            return ChannelDefaultId;

        var channelId = showNotification ? ChannelDefaultId : ChannelSilentId;
        var importance = showNotification ? NotificationImportance.Low : NotificationImportance.Min;
        var name = showNotification ? "Tarantula Background Sync" : "Tarantula Silent Sync";

        var manager = (NotificationManager?)GetSystemService(NotificationService);
        if (manager is not null && manager.GetNotificationChannel(channelId) is null)
        {
            var channel = new NotificationChannel(channelId, name, importance)
            {
                Description = "Keeps Tarantula connected to your hub in the background"
            };
            channel.SetShowBadge(false);
            manager.CreateNotificationChannel(channel);
        }

        return channelId;
    }

    public static void SyncState(Context context, bool keepConnected, bool showNotification)
    {
        var intent = new Intent(context, typeof(TarantulaForegroundService));
        if (keepConnected)
        {
            intent.PutExtra(ExtraShowNotification, showNotification);
            if (OperatingSystem.IsAndroidVersionAtLeast(26))
            {
                context.StartForegroundService(intent);
            }
            else
            {
                context.StartService(intent);
            }
        }
        else
        {
            context.StopService(intent);
        }
    }
}
