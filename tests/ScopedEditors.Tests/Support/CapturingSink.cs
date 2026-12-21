using System.Collections.Concurrent;
using Avalonia.Logging;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests;

/// <summary>
/// Takes every line Avalonia's logger is given, once a test has put it in <see cref="Logger.Sink"/>, where the test puts
/// back what was there before.
/// </summary>
internal sealed class CapturingSink : ILogSink
{
    private readonly ConcurrentQueue<Line> _lines = new();

    public bool IsEnabled(LogEventLevel level, string area) => true;

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate) =>
        _lines.Enqueue(new Line(level, area, source, messageTemplate, []));

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues) =>
        _lines.Enqueue(new Line(level, area, source, messageTemplate, propertyValues));

    /// <summary>Each line whose template begins with <paramref name="start"/>, or every line, as the logger was given it, in order.</summary>
    internal Line[] Lines(string start = "") => [.. _lines.Where(line => line.Template.StartsWith(start, StringComparison.Ordinal))];

    /// <summary>Each line whose first value is one of the keys: its level, area, template and values, in order.</summary>
    internal (LogEventLevel Level, string Area, string Template, string Values)[] About(IReadOnlyCollection<string> keys) =>
    [
        .. _lines.Where(line => line.Values is [string key, ..] && keys.Contains(key))
                 .Select(line => (line.Level, line.Area, line.Template, string.Join(' ', line.Values))),
    ];

    /// <summary>Each line of the area and kind <paramref name="tag"/> names, <c>[Editor.LinkFailed]</c>, in order.</summary>
    internal (LogEventLevel Level, string Area, string Template, string Values)[] Tagged(string tag) =>
    [
        .. Lines(tag).Select(line => (line.Level, line.Area, line.Template, string.Join(' ', line.Values))),
    ];

    /// <summary>A line as Avalonia's logger was given it: its values apart from its template, the first hole's first.</summary>
    internal sealed record Line(LogEventLevel Level, string Area, object? Source, string Template, object?[] Values);
}
