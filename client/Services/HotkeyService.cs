namespace client.Services;

public interface IHotkeyService : IDisposable
{
    event Action? CopyHotkeyPressed;
    event Action? PasteHotkeyPressed;

    void Register(string copyHotkey, string pasteHotkey);
    void UnregisterAll();
}

/// <summary>
/// Placeholder for Windows global hotkey registration (RegisterHotKey / SharpHook).
/// </summary>
public class HotkeyService : IHotkeyService
{
#pragma warning disable CS0067
    public event Action? CopyHotkeyPressed;
    public event Action? PasteHotkeyPressed;
#pragma warning restore CS0067

    public void Register(string copyHotkey, string pasteHotkey)
    {
        // TODO: Hook platform-specific global hotkeys.
    }

    public void UnregisterAll()
    {
        // TODO: Unregister global hotkeys.
    }

    public void Dispose()
    {
        UnregisterAll();
    }
}
