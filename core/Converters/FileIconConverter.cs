using System.Globalization;
using System.IO;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace client.Converters;

public class FileIconConverter : IValueConverter
{
    public static readonly FileIconConverter Instance = new();

    private static readonly HashSet<string> ImageExts = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".gif", ".webp", ".bmp", ".svg", ".ico", ".heic", ".avif"
    };

    private static readonly HashSet<string> VideoExts = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".mkv", ".mov", ".avi", ".webm", ".wmv", ".flv", ".m4v"
    };

    private static readonly HashSet<string> ArchiveExts = new(StringComparer.OrdinalIgnoreCase)
    {
        ".zip", ".rar", ".7z", ".tar", ".gz", ".bz2", ".xz", ".zst"
    };

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var ext = value is string name ? Path.GetExtension(name) : string.Empty;

        var key = ext switch
        {
            _ when ImageExts.Contains(ext) => "IconImage",
            _ when VideoExts.Contains(ext) => "IconVideo",
            _ when ArchiveExts.Contains(ext) => "IconArchive",
            _ => "IconDoc"
        };

        if (Application.Current is not null &&
            Application.Current.TryGetResource(key, Application.Current.ActualThemeVariant, out var res) &&
            res is StreamGeometry geometry)
        {
            return geometry;
        }

        return null;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
