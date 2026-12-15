using System.Collections.Concurrent;
using Avalonia.Logging;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests;

/// <summary>
/// Takes every line Avalonia's logger is given, once a test has put it in <see cref="Logger.Sink"/>, where the test puts
/// back what was there before.
/// </summary>
internal sealed class CapturingSink : ILogSink
{
    private readonly ConcurrentQueue<(LogEventLevel Level, string Area, string Template, object?[] Values)> _lines = new();

    public bool IsEnabled(LogEventLevel level, string area) => true;

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate) =>
        _lines.Enqueue((level, area, messageTemplate, []));

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues) =>
        _lines.Enqueue((level, area, messageTemplate, propertyValues));

    /// <summary>Each line whose first value is one of the keys: its level, area, template and values, in order.</summary>
    internal (LogEventLevel Level, string Area, string Template, string Values)[] About(IReadOnlyCollection<string> keys) =>
    [
        .. _lines.Where(line => line.Values is [string key, ..] && keys.Contains(key))
                 .Select(line => (line.Level, line.Area, line.Template, string.Join(' ', line.Values))),
    ];

    /// <summary>Each line of the area and kind <paramref name="tag"/> names, <c>[Editor.LinkFailed]</c>, in order.</summary>
    internal (LogEventLevel Level, string Area, string Template, string Values)[] Tagged(string tag) =>
    [
        .. _lines.Where(line => line.Template.StartsWith(tag, StringComparison.Ordinal))
                 .Select(line => (line.Level, line.Area, line.Template, string.Join(' ', line.Values))),
    ];
}
