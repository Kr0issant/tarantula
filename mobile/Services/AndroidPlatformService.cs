using Android.Content;
using Android.Webkit;
using AndroidX.Core.Content;
using client.Services;

namespace mobile.Services;

public class AndroidPlatformService : IPlatformService
{
    public void OpenFolder(string? fileOrFolderPath)
    {
        if (string.IsNullOrWhiteSpace(fileOrFolderPath))
            return;

        try
        {
            var context = Android.App.Application.Context;
            var file = new Java.IO.File(fileOrFolderPath);
            if (!file.Exists() || file.IsDirectory)
                return;

            var uri = FileProvider.GetUriForFile(context, "com.tarantula.mobile.fileprovider", file);
            var ext = Path.GetExtension(fileOrFolderPath).TrimStart('.').ToLowerInvariant();
            var mime = MimeTypeMap.Singleton?.GetMimeTypeFromExtension(ext) ?? "*/*";

            var intent = new Intent(Intent.ActionView);
            intent.SetDataAndType(uri, mime);
            intent.AddFlags(ActivityFlags.NewTask | ActivityFlags.GrantReadUriPermission);
            context.StartActivity(intent);
        }
        catch
        {
            // Ignore if no app can handle the file type.
        }
    }

    public string GetDefaultPermanentFolder()
    {
        var downloads = Android.OS.Environment.GetExternalStoragePublicDirectory(
            Android.OS.Environment.DirectoryDownloads)?.AbsolutePath;

        return !string.IsNullOrEmpty(downloads)
            ? Path.Combine(downloads, "Tarantula")
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal), "Tarantula");
    }
}
