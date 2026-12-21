using System.Text.RegularExpressions;
using Avalonia.Logging;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Logging;

/// <summary>
/// The family's form for a log line (Bennewitz.Ninja.Templates' <c>plans/00014</c>, decisions 2 and 3; this repository's
/// <c>plans/00010</c>, decision 11), held over a line as Avalonia's logger is given it: an <c>[Area.Kind]</c> tag, then
/// camelCase pairs, each value a hole named for its key in PascalCase, the same hole quoted by hand, or a word. A Warning's,
/// an Error's and a Fatal's cause is in <c>reason=</c>. Each hole takes one value, text, a number or a truth value, and a
/// hole left bare holds no white space and no quote, so that its pair ends where the next begins.
/// </summary>
/// <remarks>
/// Avalonia's logger takes a template and its values apart, the first hole's first, and no exception: one given as a value
/// is written whole by a host's sink, its stack inside the line. <see cref="LogLineFormTests"/> holds this to what it must
/// refuse.
/// </remarks>
internal static partial class LogLineForm
{
    /// <summary>Asserts that a line of <paramref name="template"/> and <paramref name="values"/>, at <paramref name="level"/>, is in the form.</summary>
    internal static void Holds(LogEventLevel level, string template, IReadOnlyList<object?> values)
    {
        Match line = Line().Match(template);
        Assert.True(line.Success, $"Not an [Area.Kind] tag followed by key=value pairs: {template}");

        HashSet<string> keys = new(StringComparer.Ordinal);
        int filled = 0;
        foreach (Capture pair in line.Groups["pair"].Captures)
        {
            Match parsed = Pair().Match(pair.Value);
            Assert.True(parsed.Success, $"Not a camelCase key=value pair: {pair.Value}, in {template}");

            string key = parsed.Groups["key"].Value;
            Assert.True(keys.Add(key), $"The key {key} is given twice: {template}");

            bool isQuoted = parsed.Groups["quoted"].Success;
            Group hole = parsed.Groups[isQuoted ? "quoted" : "bare"];
            if (hole.Success)
            {
                Assert.Equal(char.ToUpperInvariant(key[0]) + key[1..], hole.Value);
                Assert.True(filled < values.Count, $"No value for {{{hole.Value}}}: {template}");
                HoldsValue(values[filled++], isQuoted, hole.Value, template);
            }
        }

        Assert.True(filled == values.Count, $"{values.Count} values for {filled} holes: {template}");
        Assert.True(level < LogEventLevel.Warning || keys.Contains("reason"), $"A {level} line without its reason: {template}");
    }

    private static void HoldsValue(object? value, bool isQuoted, string hole, string template)
    {
        Assert.True(value is string or bool or int or long or double or decimal or float or short or byte or uint or ulong,
            $"{{{hole}}} holds {value?.GetType().Name ?? "null"}, which the form does not write as it is: {template}");
        Assert.False(!isQuoted && value is string text && (text.Length == 0 || text.Any(c => char.IsWhiteSpace(c) || c == '"')),
            $"{{{hole}}} is bare, and its value '{value}' would run into the next pair: {template}");
    }

    [GeneratedRegex(@"^\[[A-Z][A-Za-z]*\.[A-Z][A-Za-z]*\](?: (?<pair>[^ ]+))*\z", RegexOptions.CultureInvariant)]
    private static partial Regex Line();

    [GeneratedRegex(
        @"^(?<key>[a-z][A-Za-z0-9]*)=(?:""\{(?<quoted>[A-Z][A-Za-z0-9]*)\}""|\{(?<bare>[A-Z][A-Za-z0-9]*)\}|(?<word>[A-Za-z0-9]+))\z",
        RegexOptions.CultureInvariant)]
    private static partial Regex Pair();
}
