namespace Models;

public record class ClipboardEntry(
    string SenderNickname,
    string Text,
    DateTime CreatedAt
);
