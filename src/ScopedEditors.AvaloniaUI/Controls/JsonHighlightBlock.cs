using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;

/// <summary>
/// A <see cref="ScrollViewer"/> that shows a JSON string, read-only and selectable, with syntax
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
/// To Avalonia's styling it is a <see cref="ScrollViewer"/>, its style key (decision 7): the
/// host's theme and styles for one reach it, a style naming <c>JsonHighlightBlock</c> selects
/// nothing, and a host's selects it alone as <c>ScrollViewer.JsonHighlight</c>, and its text as
/// <c>SelectableTextBlock.JsonHighlightText</c>. ⚠ Its padding, and its horizontal bar, which
/// shows once a line is wider than the view, are its default values, so a host's style that sets
/// either for every <see cref="ScrollViewer"/> replaces them.
/// </para>
/// <para>
/// Its automation id is <c>JsonHighlight</c>, whatever its <c>x:Name</c>, and its text's is its
/// own and then <c>#text</c>; its name and its tooltip are the host's words, or the defaults of
/// <see cref="WrapperStrings"/>. What a host sets on it, or gives it by a style, wins over each,
/// and an element that labels it names it. Its tooltip shows over its text too, as soon as it
/// would over the block, and always at the pointer: a placement set on the block holds beside
/// the text alone. The block raises <see cref="ToolTip.ToolTipOpeningEvent"/>, by which a host
/// may keep it shut, and <see cref="ToolTip.ToolTipClosingEvent"/> wherever it shows.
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
public sealed class JsonHighlightBlock : ScrollViewer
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
    //  Its text
    // ─────────────────────────────────────────────────────────────────────────

    // ⚠ With no fill the pointer finds a text by its letters alone, so its tooltip would close at
    // each gap between two words or two lines and open again at the next, while the pointer only
    // passes over it and while it selects.
    private readonly SelectableTextBlock _textBlock = new()
    {
        Classes = { EditorClasses.JsonHighlightText },
        Background = EditorColors.NoFill,
        FontFamily = new FontFamily("Cascadia Mono,Consolas,Courier New,monospace"),
        FontSize = 12,
        TextWrapping = TextWrapping.NoWrap,
        VerticalAlignment = VerticalAlignment.Top,
    };

    static JsonHighlightBlock()
    {
        HorizontalScrollBarVisibilityProperty.OverrideDefaultValue<JsonHighlightBlock>(ScrollBarVisibility.Auto);
        PaddingProperty.OverrideDefaultValue<JsonHighlightBlock>(new Thickness(12));
        AutomationProperties.AutomationIdProperty.OverrideDefaultValue<JsonHighlightBlock>(EditorAutomationIds.JsonHighlight);
    }

    /// <summary>
    /// Create a new <see cref="JsonHighlightBlock"/>, its name and its tooltip the host's words, or
    /// the defaults of <see cref="WrapperStrings"/>.
    /// </summary>
    public JsonHighlightBlock()
    {
        Classes.Add(EditorClasses.JsonHighlight);

        // Words the host may give are no default values. At a style's priority they give way to a
        // host's style as a default value does.
        string name = WrapperStrings.NameJson;
        Bind(
            AutomationProperties.NameProperty,
            this.GetObservable(AutomationProperties.LabeledByProperty, label => label is null ? name : null),
            BindingPriority.Style);
        SetValue(ToolTip.TipProperty, WrapperStrings.TipJson, BindingPriority.Style);

        _textBlock.Bind(
            AutomationProperties.AutomationIdProperty,
            this.GetObservable(AutomationProperties.AutomationIdProperty, id => id + EditorAutomationIds.Text),
            BindingPriority.Style);

        // ⚠ A tip that is a control can be shown by one element alone: with it on both, the second
        // to open throws. So the text takes none of those, and pointed at then shows the block's,
        // the nearest above it.
        _textBlock.Bind(
            ToolTip.TipProperty,
            this.GetObservable(ToolTip.TipProperty, tip => tip is Control ? null : tip),
            BindingPriority.Style);
        _textBlock.Bind(ToolTip.ShowDelayProperty, this.GetObservable(ToolTip.ShowDelayProperty), BindingPriority.Style);
        _textBlock.Bind(ToolTip.BetweenShowDelayProperty, this.GetObservable(ToolTip.BetweenShowDelayProperty), BindingPriority.Style);
        ToolTip.AddToolTipOpeningHandler(_textBlock, (_, e) => RaiseEvent(e));
        ToolTip.AddToolTipClosingHandler(_textBlock, (_, e) => RaiseEvent(e));
        Content = _textBlock;
    }

    /// <inheritdoc/>
    protected override Type StyleKeyOverride => typeof(ScrollViewer);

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
                        i = Math.Min(i + 2, json.Length); // a text cut off after the backslash holds nothing it escapes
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