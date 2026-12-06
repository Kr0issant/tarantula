using System.Collections.Concurrent;
using Models;

namespace Services;

public class ClipboardHistoryService
{
    private ConcurrentQueue<ClipboardEntry> _queue;

    public ClipboardHistoryService()
    {
        _queue = new ConcurrentQueue<ClipboardEntry>();
    }

    public void AddEntry(string senderNickname, string text)
    {
        if (_queue.Count >= ServerConfig.CLIPBOARD_HISTORY_LIMIT)
        {
            _queue.TryDequeue(out _);
        }
        _queue.Enqueue(new ClipboardEntry(senderNickname, text, DateTime.UtcNow));
    }

    public List<ClipboardEntry> GetAllEntries()
    {
        return _queue.ToList();
    }
}