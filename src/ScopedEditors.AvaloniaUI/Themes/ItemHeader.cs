using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.VisualTree;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

/// <summary>
/// The text the header of a tree's item, a grid's group or a table's column shows, which the id of the part inside it holds,
/// so that the part is told from another item's whatever items come or go before it (<c>plans/00010</c>, decision 9).
/// </summary>
internal static class ItemHeader
{
    /// <summary>The names of the two texts a grid writes beside a group's key: the property grouped by, and a count.</summary>
    private static readonly string[] BesideTheKey = ["PART_PropertyNameElement", "PART_ItemCountElement"];

    private static readonly AttachedProperty<Listener?> ListenerProperty =
        AvaloniaProperty.RegisterAttached<TextBlock, Listener?>("Listener", typeof(ItemHeader));

    /// <summary>
    /// The text <paramref name="item"/>'s header shows, each run of white space in it one space: the header itself where it is
    /// a string, and otherwise the first text it presents. Empty where it shows no text, and null where no template has been
    /// applied to the item, which then has no part either.
    /// </summary>
    /// <remarks>
    /// Each text block it reads is heard from then on, so that the item's part takes the new text as one changes: a node
    /// renamed, or a group header a grid gives another group.
    /// </remarks>
    internal static string? Read(Control item) => item switch
    {
        TreeViewItem { Header: string header } => OneSpaced(header),
        TreeViewItem { HeaderPresenter: { } presenter } => OneSpaced(FirstText(presenter)),
        TableViewColumnHeader { Content: string header } => OneSpaced(header),
        TableViewColumnHeader or DataGridRowGroupHeader when item.GetVisualChildren().Any() => OneSpaced(FirstText(item)),
        _ => null,
    };

    /// <summary>The text <paramref name="block"/> holds, as its automation peer reads it.</summary>
    private static string? TextOf(TextBlock block) => block.Inlines?.Text ?? block.Text;

    private static string? FirstText(Visual shown)
    {
        foreach (Visual child in shown.GetVisualChildren())
        {
            if (child is TextBlock block)
            {
                if (BesideTheKey.Contains(block.Name))
                {
                    continue;
                }

                string? text = Listen(block);
                if (block.IsVisible && !string.IsNullOrWhiteSpace(text))
                {
                    return text;
                }
            }

            if (child.IsVisible && FirstText(child) is { } inside)
            {
                return inside;
            }
        }

        return null;
    }

    private static string OneSpaced(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        StringBuilder? spaced = null;
        for (int i = 0; i < text.Length; i++)
        {
            bool space = char.IsWhiteSpace(text[i]);
            bool repeated = space && i > 0 && char.IsWhiteSpace(text[i - 1]);
            if (spaced is null && (repeated || (space && text[i] != ' ')))
            {
                spaced = new StringBuilder(text, 0, i, text.Length);
            }

            if (!repeated)
            {
                spaced?.Append(space ? ' ' : text[i]);
            }
        }

        return spaced?.ToString() ?? text;
    }

    private static string? Listen(TextBlock block)
    {
        if (block.GetValue(ListenerProperty) is not { } listener)
        {
            listener = new Listener(block);
            block.SetValue(ListenerProperty, listener);
        }

        return listener.Read();
    }

    /// <summary>Tells an item's row as a text in the item's header changes, whether the text is a block's own or its inlines'.</summary>
    /// <remarks>
    /// ⚠ A block raises nothing of its own as one of its inlines changes: a collection of inlines tells only of those added to it
    /// and taken from it, and neither it nor the block of a run's new text. So each inline is heard, at whatever depth.
    /// </remarks>
    private sealed class Listener
    {
        private readonly TextBlock _block;
        private readonly List<InlineCollection> _collections = [];
        private readonly List<Inline> _inlines = [];
        private string? _read;

        internal Listener(TextBlock block)
        {
            _block = block;
            block.PropertyChanged += OnPropertyChanged;
            Hear(block.Inlines);
        }

        internal string? Read() => _read = TextOf(_block);

        private void Hear(InlineCollection? collection)
        {
            if (collection is null)
            {
                return;
            }

            collection.Invalidated += OnInlinesChanged;
            _collections.Add(collection);
            foreach (Inline inline in collection)
            {
                inline.PropertyChanged += OnInlinePropertyChanged;
                _inlines.Add(inline);
                if (inline is Span span)
                {
                    Hear(span.Inlines);
                }
            }
        }

        private void HearInlinesAnew()
        {
            _collections.ForEach(collection => collection.Invalidated -= OnInlinesChanged);
            _collections.Clear();
            _inlines.ForEach(inline => inline.PropertyChanged -= OnInlinePropertyChanged);
            _inlines.Clear();
            Hear(_block.Inlines);
        }

        private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == Visual.IsVisibleProperty)
            {
                Tell();
            }
            else if (e.Property == TextBlock.TextProperty)
            {
                TellOfText();
            }
            else if (e.Property == TextBlock.InlinesProperty)
            {
                OnInlinesChanged(sender, e);
            }
        }

        private void OnInlinesChanged(object? sender, EventArgs e)
        {
            HearInlinesAnew();
            TellOfText();
        }

        private void OnInlinePropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == Run.TextProperty)
            {
                TellOfText();
            }
            else if (e.Property == Span.InlinesProperty)
            {
                OnInlinesChanged(sender, e);
            }
        }

        private void TellOfText()
        {
            if (!string.Equals(TextOf(_block), _read, StringComparison.Ordinal))
            {
                Tell();
            }
        }

        private void Tell()
        {
            if (_block.GetVisualAncestors().FirstOrDefault(static above => above is TreeViewItem or DataGridRowGroupHeader or TableViewColumnHeader) is Control item)
            {
                EditorParts.ConcernPartsOf(item);
            }
        }
    }
}
