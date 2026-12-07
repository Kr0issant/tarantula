using Models;

namespace Services;

public class ClipboardHistoryService
{
    private readonly Queue<ClipboardEntry> _queue = new();
    private readonly Lock _lock = new();

    public ClipboardEntry AddEntry(string senderNickname, string text)
    {
        var entry = new ClipboardEntry(senderNickname, text, DateTime.UtcNow);
        lock (_lock)
        {
            while (_queue.Count >= ServerConfig.CLIPBOARD_HISTORY_LIMIT)
            {
                _queue.Dequeue();
            }
            _queue.Enqueue(entry);
        }
        return entry;
    }

    public List<ClipboardEntry> GetAllEntries()
    {
        lock (_lock)
        {
            return _queue.ToList();
        }
    }
}
