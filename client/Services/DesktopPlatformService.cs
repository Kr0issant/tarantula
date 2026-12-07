using System.IO;

namespace client.Services;

public class DesktopPlatformService : IPlatformService
{
    public void OpenFolder(string? fileOrFolderPath)
    {
        ShellHelper.OpenFolder(fileOrFolderPath);
    }

    public string GetDefaultPermanentFolder()
    {
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Downloads");
    }
}
