using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace client.Services;

public static class ShellHelper
{
    public static void OpenFolder(string? fileOrFolderPath)
    {
        if (string.IsNullOrWhiteSpace(fileOrFolderPath))
            return;

        try
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                if (File.Exists(fileOrFolderPath))
                {
                    Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{fileOrFolderPath}\"")
                    {
                        UseShellExecute = true
                    });
                    return;
                }

                var dir = Directory.Exists(fileOrFolderPath)
                    ? fileOrFolderPath
                    : Path.GetDirectoryName(fileOrFolderPath);

                if (!string.IsNullOrEmpty(dir))
                {
                    Process.Start(new ProcessStartInfo("explorer.exe", $"\"{dir}\"")
                    {
                        UseShellExecute = true
                    });
                }
            }
            else
            {
                var dir = Directory.Exists(fileOrFolderPath)
                    ? fileOrFolderPath
                    : Path.GetDirectoryName(fileOrFolderPath);

                if (!string.IsNullOrEmpty(dir))
                {
                    var opener = RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? "open" : "xdg-open";
                    var psi = new ProcessStartInfo(opener)
                    {
                        UseShellExecute = false
                    };
                    psi.ArgumentList.Add(dir);
                    Process.Start(psi);
                }
            }
        }
        catch
        {
            // Ignore OS shell launch failures.
        }
    }
}
