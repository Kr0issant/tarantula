using client.Services;

namespace mobile.Services;

public class AndroidPlatformService : IPlatformService
{
    public void OpenFolder(string? fileOrFolderPath)
    {
        // Implemented in Phase 3 via Android FileProvider + Intent.ActionView.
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
