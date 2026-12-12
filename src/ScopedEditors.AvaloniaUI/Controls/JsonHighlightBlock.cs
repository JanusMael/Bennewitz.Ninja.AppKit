using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;

/// <summary>
/// A read-only, selectable control that renders a JSON string with syntax
/// highlighting, each key, string, number and keyword a <see cref="Run"/> of its
/// style class, which the palette's styles colour (<c>plans/00010</c>, decision 4).
/// </summary>
/// <remarks>
/// Uses Avalonia's native <see cref="SelectableTextBlock"/> + <see cref="InlineCollection"/>
/// so there are no extra NuGet dependencies and the control is fully trimming-safe.
/// <para>
/// The colours are VS Code's Light+ and Dark+, the palette's <c>LE.Json*Brush</c> keys,
/// so the JSON looks immediately familiar to most developers. A change of theme
/// recolours the runs through their styles, with nothing rebuilt.
/// </para>
/// <para>
/// ⚠ <b>A run's styles are applied again at each measure.</b> A style added while
/// the text is shown, to the application or to any element above it, takes every
/// element's styles away, and Avalonia applies them again only to a layoutable
/// element, at its next measure; a <see cref="Run"/> is none, and would keep the
/// text's colour until it was attached again (measured 2026-12-11, Avalonia 12.1.3:
/// <c>StyledElement.InvalidateStyles</c>, <c>Layoutable.MeasureCore</c>). Applying
/// styles that are already applied costs nothing.
/// </para>
/// </remarks>
public sealed class JsonHighlightBlock : UserControl
{
    // ─────────────────────────────────────────────────────────────────────────
    //  Styled property
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>JSON string to display with syntax highlighting.</summary>
    public static readonly StyledProperty<string?> JsonProperty =
        AvaloniaProperty.Register<JsonHighlightBlock, string?>(nameof(Json));

    /// <summary>JSON string to display with syntax highlighting.</summary>
    public string? Json
    {
        get => GetValue(JsonProperty);
        set => SetValue(JsonProperty, value);
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Internal controls
    // ─────────────────────────────────────────────────────────────────────────

    private readonly SelectableTextBlock _textBlock;

    /// <summary>Create a new <see cref="JsonHighlightBlock"/>.</summary>
    public JsonHighlightBlock()
    {
        _textBlock = new SelectableTextBlock
        {
            FontFamily = new FontFamily("Cascadia Mono,Consolas,Courier New,monospace"),
            FontSize = 12,
            TextWrapping = TextWrapping.NoWrap,
            VerticalAlignment = VerticalAlignment.Top,
        };

        Content = new ScrollViewer
        {
            Content = _textBlock,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Padding = new Thickness(12),
        };
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == JsonProperty)
        {
            RebuildInlines();
        }
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        if (_textBlock.Inlines is { } inlines)
        {
            foreach (Inline inline in inlines)
            {
                inline.ApplyStyling();
            }
        }

        return base.MeasureOverride(availableSize);
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Inline builder
    // ─────────────────────────────────────────────────────────────────────────

    private void RebuildInlines()
    {
        string json = Json ?? string.Empty;
        InlineCollection inlines = _textBlock.Inlines ??= new InlineCollection();
        inlines.Clear();

        foreach (JsonToken token in JsonTokenizer.Tokenize(json))
        {
            Run run = new() { Text = token.Text };
            if (ClassOf(token.Type) is { } name)
            {
                run.Classes.Add(name);
            }

            inlines.Add(run);
        }
    }

    private static string? ClassOf(JsonTokenType type)
    {
        return type switch
        {
            JsonTokenType.Key => EditorClasses.JsonKey,
            JsonTokenType.String => EditorClasses.JsonString,
            JsonTokenType.Number => EditorClasses.JsonNumber,
            JsonTokenType.Keyword => EditorClasses.JsonKeyword,
            var _ => null, // Default + Punctuation inherit the theme foreground
        };
    }
}

// ─────────────────────────────────────────────────────────────────────────────
//  JSON tokeniser
// ─────────────────────────────────────────────────────────────────────────────

internal enum JsonTokenType
{
    Default,
    Key,
    String,
    Number,
    Keyword,
    Punctuation
}

internal sealed record JsonToken(string Text, JsonTokenType Type);

/// <summary>
/// Minimal JSON tokeniser that produces <see cref="JsonToken"/> values whose
/// <see cref="JsonToken.Text"/> concatenation equals the original input.
/// String keys are identified by looking ahead for a colon after the closing quote.
/// </summary>
internal static class JsonTokenizer
{
    public static IEnumerable<JsonToken> Tokenize(string json)
    {
        int i = 0;
        while (i < json.Length)
        {
            char c = json[i];

            // ── String (key or value) ─────────────────────────────────────────
            if (c == '"')
            {
                int start = i++; // i now points to char after opening quote
                while (i < json.Length)
                {
                    if (json[i] == '\\')
                    {
                        i += 2;
                        continue;
                    } // escape sequence

                    if (json[i] == '"')
                    {
                        i++;
                        break;
                    } // closing quote

                    i++;
                }

                string text = json[start..i];
                bool isKey = NextNonWs(json, i) == ':';
                yield return new JsonToken(text, isKey ? JsonTokenType.Key : JsonTokenType.String);
                continue;
            }

            // ── Number ────────────────────────────────────────────────────────
            if (c == '-' || char.IsAsciiDigit(c))
            {
                int start = i;
                if (c == '-')
                {
                    i++;
                }

                while (i < json.Length && IsNumericBodyChar(json[i]))
                {
                    i++;
                }

                yield return new JsonToken(json[start..i], JsonTokenType.Number);
                continue;
            }

            // ── Keyword: true / false / null ──────────────────────────────────
            if (char.IsAsciiLetter(c))
            {
                int start = i;
                while (i < json.Length && char.IsAsciiLetter(json[i]))
                {
                    i++;
                }

                yield return new JsonToken(json[start..i], JsonTokenType.Keyword);
                continue;
            }

            // ── Structural punctuation ────────────────────────────────────────
            if (c is '{' or '}' or '[' or ']' or ':' or ',')
            {
                yield return new JsonToken(json[i..(i + 1)], JsonTokenType.Punctuation);
                i++;
                continue;
            }

            // ── Whitespace / other (newlines, spaces, tabs) ───────────────────
            {
                int start = i;
                while (i < json.Length && !IsTokenStart(json[i]))
                {
                    i++;
                }

                if (i == start)
                {
                    i++; // safety: always advance on unexpected char
                }

                yield return new JsonToken(json[start..i], JsonTokenType.Default);
            }
        }
    }

    /// <summary>Peek at the next non-whitespace character after position <paramref name="from"/>.</summary>
    private static char? NextNonWs(string s, int from)
    {
        while (from < s.Length)
        {
            if (!char.IsWhiteSpace(s[from]))
            {
                return s[from];
            }

            from++;
        }

        return null;
    }

    private static bool IsNumericBodyChar(char c)
    {
        return char.IsAsciiDigit(c) || c is '.' or 'e' or 'E' or '+' or '-';
    }

    /// <summary>Returns true for characters that begin a new token (not whitespace).</summary>
    private static bool IsTokenStart(char c)
    {
        return c == '"'
               || char.IsAsciiDigit(c)
               || char.IsAsciiLetter(c)
               || c is '{' or '}' or '[' or ']' or ':' or ','
               || c == '-';
    }
}