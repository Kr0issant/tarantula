namespace client.Services;

public interface IPlatformService
{
    void OpenFolder(string? fileOrFolderPath);
    string GetDefaultPermanentFolder();
}
