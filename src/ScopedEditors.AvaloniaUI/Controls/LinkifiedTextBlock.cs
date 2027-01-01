using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Logging;
using Avalonia.Media;
using Bennewitz.Ninja.ScopedEditors.Abstractions;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;

/// <summary>
/// A <see cref="TextBlock"/> that shows a description with each address in it as a link and, where the host gives an
/// <see cref="IEnvVarLinks"/>, each environment variable's name as one too.
/// </summary>
/// <remarks>
/// <para>
/// A link is a <see cref="HyperlinkButton"/> in the text's own line, which wraps with the prose around it: Tab reaches
/// it, Enter and Space press it and UI Automation invokes it, and its name and its tooltip say what a press does
/// (<c>plans/00010</c>, decision 9), which it does as the press begins. An address opens in the user's browser. A
/// variable's name goes where the host's <see cref="IEnvVarLinks.Navigate"/> takes it; with no contract in reach it is
/// plain text, as is an address that is no absolute one, since a link that can do nothing is none.
/// </para>
/// <para>
/// An address carries the style class <see cref="EditorClasses.Link"/>, and <see cref="EditorClasses.Visited"/> as well
/// once it has been opened in this process; a variable's name carries <see cref="EditorClasses.EnvVar"/>. The palette's
/// styles colour each by its class (decision 4), so a description on screen follows a change of theme, and a host's key,
/// or its style for the class, wins. The styles of <c>Themes/EditorControls.axaml</c> take back what a theme gives a
/// button, so that each looks like the text of its line.
/// </para>
/// <para>
/// To Avalonia's styling the text is a <see cref="TextBlock"/>, its style key: the host's theme and styles for one reach
/// it, a style naming <c>LinkifiedTextBlock</c> selects nothing, and a host's selects it alone as
/// <c>TextBlock.LinkifiedText</c>, by its style class <see cref="EditorClasses.LinkifiedText"/>. Its automation id is
/// <c>LinkifiedText</c>, whatever its <c>x:Name</c>, unless the host sets one or gives it one by a style, and each link's
/// is built from it.
/// </para>
/// </remarks>
public sealed partial class LinkifiedTextBlock : TextBlock
{
    /// <summary>What is written when handing an address over fails: the family's form, filled by the logger.</summary>
    internal const string LinkFailedLine = "[Editor.LinkFailed] reason={Reason}";

    /// <summary>What an address ends before: the punctuation, the quotes and the markdown a sentence puts after one.</summary>
    private const string EndsASentence = ".,;:!?…'’”»`*";

    /// <summary>The brackets a sentence may put an address in, each closing one at the place of the one that opens it.</summary>
    private const string OpeningBrackets = "([{", ClosingBrackets = ")]}";

    /// <summary>
    /// The host's contract for environment variables, inherited: set once on a window or a view, it reaches every
    /// description below it, whenever it is set.
    /// </summary>
    public static readonly AttachedProperty<IEnvVarLinks?> EnvVarLinksProperty =
        AvaloniaProperty.RegisterAttached<LinkifiedTextBlock, StyledElement, IEnvVarLinks?>("EnvVarLinks", inherits: true);

    /// <summary>
    /// The source text to linkify. Separate from <see cref="TextBlock.Text"/>
    /// because TextBlock treats <c>Text</c> and <c>Inlines</c> as mutually
    /// exclusive — setting Text clears Inlines on the next layout pass.
    /// </summary>
    public static readonly StyledProperty<string?> SourceTextProperty =
        AvaloniaProperty.Register<LinkifiedTextBlock, string?>(nameof(SourceText));

    /// <summary>
    /// What a link's words take from their button, each bound as a value of their own. A value they only inherited would
    /// lose to a host's style for every text block, and to the colour a theme gives the part that presents a button's
    /// content, or any text in a disabled control.
    /// </summary>
    private static readonly AvaloniaProperty[] TakenFromTheButton =
    [
        ForegroundProperty, TextDecorationsProperty, FontFamilyProperty, FontSizeProperty, FontStyleProperty, FontWeightProperty, FontStretchProperty,
    ];

    /// <summary>
    /// The addresses opened in this process, which a line built later marks, each by its <see cref="Uri.AbsoluteUri"/>:
    /// two <see cref="Uri"/>s that lead to two parts of one page are equal, since a comparison leaves the fragment out.
    /// </summary>
    private static readonly HashSet<string> Visited = new(StringComparer.Ordinal);

    /// <summary>The links of the line as it is now.</summary>
    private readonly List<LinkInLine> _links = [];

    /// <summary>The link that had the focus before the text was arranged, while the text is arranged and gives it back.</summary>
    private HyperlinkButton? _givenTheFocusBack;

    static LinkifiedTextBlock() =>
        AutomationProperties.AutomationIdProperty.OverrideDefaultValue<LinkifiedTextBlock>(EditorAutomationIds.LinkifiedText);

    /// <summary>Create a new <see cref="LinkifiedTextBlock"/>.</summary>
    public LinkifiedTextBlock()
    {
        Classes.Add(EditorClasses.LinkifiedText);

        // Set, where a default value would lose to a host's style for every text block: a description is a paragraph, and
        // one kept from wrapping ends at the edge of its row.
        TextWrapping = TextWrapping.Wrap;
    }

    /// <summary>The source text to linkify. Set this rather than <see cref="TextBlock.Text"/>,
    /// which clears the generated inlines on the next layout pass.</summary>
    public string? SourceText
    {
        get => GetValue(SourceTextProperty);
        set => SetValue(SourceTextProperty, value);
    }

    /// <summary>
    /// Hands the address of a pressed link to the user's browser and says whether it was taken: through the launcher of
    /// the window the link is in, unless a test replaces it, and <see cref="ResetForTests"/> puts it back.
    /// </summary>
    internal static Func<Visual, Uri, Task<bool>> OpenLink { get; set; } = OpenWithLauncher;

    /// <inheritdoc />
    protected override Type StyleKeyOverride => typeof(TextBlock);

    /// <summary>The contract for environment variables in reach of <paramref name="element"/>, or null.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The contract set on it, or else on the nearest element above it that has one.</returns>
    public static IEnvVarLinks? GetEnvVarLinks(StyledElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element.GetValue(EnvVarLinksProperty);
    }

    /// <summary>Gives <paramref name="element"/> and everything below it a contract for environment variables.</summary>
    /// <param name="element">A window, a view or a description.</param>
    /// <param name="value">The contract, or null for none.</param>
    public static void SetEnvVarLinks(StyledElement element, IEnvVarLinks? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(EnvVarLinksProperty, value);
    }

    /// <summary>Puts <see cref="OpenLink"/> back and forgets which addresses were opened. Test-only.</summary>
    internal static void ResetForTests()
    {
        OpenLink = OpenWithLauncher;
        Visited.Clear();
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        // A contract builds a line again only where there is one: a host may have filled the text itself, through Text.
        if (change.Property == SourceTextProperty || (change.Property == EnvVarLinksProperty && !string.IsNullOrEmpty(SourceText)))
        {
            Rebuild();
        }
        else if (change.Property == AutomationProperties.AutomationIdProperty)
        {
            _links.ForEach(Identify);
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// The focus a link is given back as its text is arranged goes no further than the text. What is above it did not hear
    /// it go, the link being out of the tree then, and a scroll viewer that heard it come would bring the link into view,
    /// which pulls back whoever scrolls the text away from it. ⚠ It is stopped here, and not as the scroll viewer asks:
    /// Avalonia 12.2 makes that request once the layout is done, when nothing tells it from one for a link a person went
    /// to. The focus of any other link is let through, since a host's handler may move it on during the arrange.
    /// </remarks>
    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);
        e.Handled |= _givenTheFocusBack is { } link && ReferenceEquals(e.Source, link);
    }

    /// <inheritdoc />
    /// <remarks>
    /// Each link first says where its words' baseline is, which the line reads as it is laid out. A control in a line of
    /// text that does not say stands on the baseline by its lower edge, or, set to the line's middle as a link was, with its
    /// words above the others, and either makes the line taller (measured 2026-12-15, Avalonia 12.1.3).
    /// </remarks>
    protected override Size MeasureOverride(Size availableSize)
    {
        _links.ForEach(StandOnTheBaseline);
        return base.MeasureOverride(availableSize);
    }

    /// <inheritdoc />
    /// <remarks>
    /// ⚠ Each time a text block is arranged it takes the controls in its text out of the visual tree and puts them back
    /// (Avalonia 12.1.3 and 12.2.1), which takes the keyboard's focus from one that has it. A text is arranged again
    /// whenever it moves in its parent, so Tab to a link that a scroll viewer had to bring into view lost the focus at
    /// once, and the next Tab began again at the window's first control. So the link that had the focus is given it back.
    /// <para>
    /// It is given back as the link comes back into the tree, before the text arranges it: a link is measured again
    /// there, and one that a host's style sizes while it has the focus would be measured without it, then change its
    /// size as the focus came back and have the text arranged again, round and round until Avalonia stops.
    /// </para>
    /// <para>
    /// It is given back only while nothing has the focus: a control that has it by then was given it since the link lost
    /// it, by a host's handler.
    /// </para>
    /// </remarks>
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (_links.Find(link => link.Button.IsFocused)?.Button is not { } focused)
        {
            return base.ArrangeOverride(finalSize);
        }

        NavigationMethod asItWasShown = focused.Classes.Contains(":focus-visible") ? NavigationMethod.Tab : NavigationMethod.Unspecified;
        focused.AttachedToVisualTree += GiveTheFocusBack;
        _givenTheFocusBack = focused;
        try
        {
            return base.ArrangeOverride(finalSize);
        }
        finally
        {
            _givenTheFocusBack = null;
            focused.AttachedToVisualTree -= GiveTheFocusBack;
        }

        void GiveTheFocusBack(object? sender, VisualTreeAttachmentEventArgs e)
        {
            if (TopLevel.GetTopLevel(focused)?.FocusManager?.GetFocusedElement() is null)
            {
                focused.Focus(asItWasShown);
            }
        }
    }

    // Matches http:// and https:// URLs, stopping at whitespace and at the marks no address holds as they are: those that set
    // off a tag or an attribute, and the punctuation of a script that puts no space after it. AddressIn leaves out the rest
    // that a sentence puts after one.
    [GeneratedRegex(@"https?://[^\s<>""。，、；：！？（）「」『』【】《》]+", RegexOptions.IgnoreCase)]
    private static partial Regex UrlPattern();

    // Matches env-var names: ALL_CAPS_WITH_UNDERSCORES or digits after leading letter.
    [GeneratedRegex(@"\b([A-Z][A-Z0-9_]*[_0-9][A-Z0-9_]*)\b")]
    private static partial Regex EnvVarPattern();

    private static Task<bool> OpenWithLauncher(Visual from, Uri address) =>
        TopLevel.GetTopLevel(from)?.Launcher.LaunchUriAsync(address) ?? Task.FromResult(false);

    private void Rebuild()
    {
        // Reset both — Text must be null for Inlines to render.
        _links.Clear();
        Inlines?.Clear();
        SetCurrentValue(TextProperty, null);

        // Split multi-sentence descriptions onto separate paragraphs *before*
        // linkification runs so the blank-line boundary survives into the
        // rendered Inlines. See DescriptionFormatter for the regex contract.
        string? source = DescriptionFormatter.SplitSentencesOntoLines(SourceText);
        if (string.IsNullOrEmpty(source))
        {
            return;
        }

        Inlines ??= new InlineCollection();
        EditorAutomationIds.Sequence roles = new();
        int pos = 0;
        Match m = UrlPattern().Match(source);
        while (m.Success)
        {
            string url = AddressIn(m.Value);
            int end = m.Index + url.Length;
            if (Uri.TryCreate(url, UriKind.Absolute, out Uri? address))
            {
                AddTextWithEnvVars(source[pos..m.Index], roles);
                AddAddress(url, address, roles);
                pos = end;
            }

            // From where the address ends, not the match, which may hold another.
            m = UrlPattern().Match(source, end);
        }

        AddTextWithEnvVars(source[pos..], roles);
    }

    /// <summary>
    /// The address <paramref name="run"/>, a text with no white space, begins with: what is before the first bracket that
    /// closes none opened in it, but for the punctuation that ends with, which is the sentence's, as in
    /// <c>(see https://example.com/docs.)</c>
    /// </summary>
    /// <remarks>
    /// A bracket that closes one opened in the address is the address's own, as in <c>https://example.com/a_(b)</c>. One that
    /// closes none ends it wherever it stands, since a markdown link shown as its address has no space inside.
    /// </remarks>
    private static string AddressIn(string run)
    {
        int end = 0;
        while (end < run.Length && !ClosesNothing(run.AsSpan(0, end + 1)))
        {
            end++;
        }

        return run.AsSpan(0, end).TrimEnd(EndsASentence).ToString();

        static bool ClosesNothing(ReadOnlySpan<char> text) =>
            ClosingBrackets.IndexOf(text[^1]) is >= 0 and var kind && text.Count(OpeningBrackets[kind]) < text.Count(ClosingBrackets[kind]);
    }

    private void AddTextWithEnvVars(string text, EditorAutomationIds.Sequence roles)
    {
        if (GetEnvVarLinks(this) is not { } links)
        {
            AddText(text);
            return;
        }

        string[] parts = EnvVarPattern().Split(text);
        for (int i = 0; i < parts.Length; i++)
        {
            if (i % 2 == 1)
            {
                AddEnvVar(parts[i], links, roles);
            }
            else
            {
                AddText(parts[i]);
            }
        }
    }

    private void AddText(string text)
    {
        if (text.Length > 0)
        {
            Inlines!.Add(new Run { Text = text });
        }
    }

    /// <summary>Adds the link of the variable <paramref name="name"/>, which goes where <paramref name="links"/> takes it.</summary>
    private void AddEnvVar(string name, IEnvVarLinks links, EditorAutomationIds.Sequence roles)
    {
        HyperlinkButton button = AddLink(name, EditorClasses.EnvVar, roles.Next(EditorAutomationIds.EnvVar, name));
        AutomationProperties.SetName(button, WrapperStrings.NameGoToEnvVarFor(name));
        ToolTip.SetTip(button, WrapperStrings.TipEnvVarFor(name, links.Describe(name)));
        button.Click += (_, e) =>
        {
            e.Handled = true;
            links.Navigate(name);
        };
    }

    /// <summary>Adds the link of <paramref name="address"/>, spelled <paramref name="url"/> in the text.</summary>
    private void AddAddress(string url, Uri address, EditorAutomationIds.Sequence roles)
    {
        HyperlinkButton button = AddLink(url, EditorClasses.Link, roles.Next(EditorAutomationIds.Link, url), address);
        string open = WrapperStrings.TipOpenLinkFor(url);
        AutomationProperties.SetName(button, open);
        ToolTip.SetTip(button, open);
        button.Click += OnClick;

        // Async void, as an event handler has to be, so whatever opening throws is caught: escaping, it would reach the
        // dispatcher and end the process over a link.
        async void OnClick(object? sender, RoutedEventArgs e)
        {
            e.Handled = true;
            try
            {
                if (!await OpenLink(this, address))
                {
                    return;
                }
            }
            catch (Exception exception)
            {
                Logger.TryGet(LogEventLevel.Warning, LogArea.Control)?.Log(this, LinkFailedLine, exception.GetType().Name);
                return;
            }

            // Every link of the line as it is by now, which may have been built again meanwhile.
            Visited.Add(address.AbsoluteUri);
            _links.ForEach(MarkIfVisited);
        }
    }

    /// <summary>Adds to the line a button that shows <paramref name="words"/> as the text around it is shown.</summary>
    /// <param name="words">The words.</param>
    /// <param name="ofKind">The style class of its kind.</param>
    /// <param name="role">Its role in the line, which its automation id ends with.</param>
    /// <param name="address">The address it opens, or null for a variable's.</param>
    /// <returns>
    /// The button, to which its caller adds what a press does. ⚠ That handler marks the click handled: a click goes on up
    /// the tree, where a button the text is in would take it for its own.
    /// </returns>
    private HyperlinkButton AddLink(string words, string ofKind, string role, Uri? address = null)
    {
        // A text block and never a string, which both themes draw without its first underscore, making the letter after
        // it an access key. In neither automation view, since the button's name holds the words.
        TextBlock text = new() { Text = words };
        AutomationProperties.SetAccessibilityView(text, AccessibilityView.Raw);

        // ⚠ It acts as the press begins. The text takes its links out of the visual tree each time it is arranged, which
        // ends a press, so one that opened as the press ended would lose it whenever the press moved what is around it.
        // ⚠ NavigateUri stays unset: given one, the button opens it itself, past OpenLink.
        HyperlinkButton button = new() { Content = text, ClickMode = ClickMode.Press, Classes = { ofKind } };
        foreach (AvaloniaProperty property in TakenFromTheButton)
        {
            text[!property] = button[!property];
        }

        LinkInLine link = new(button, text, role, address);
        Identify(link);
        MarkIfVisited(link);
        _links.Add(link);
        Inlines!.Add(new InlineUIContainer { Child = button });
        return button;
    }

    /// <summary>
    /// Says how far below the top of <paramref name="link"/>'s button its words' baseline is, so that the line sets it level
    /// with its own.
    /// </summary>
    /// <remarks>
    /// The styles and the template come first, since a link not measured since its styles changed has the old ones; they take
    /// back what a theme puts around the words. What is left around them is counted: a host's style, or a theme's where the
    /// application leaves the package's out. The button's own padding and border are read from what presents its words, since
    /// a template need not hand them on, and Semi's does not.
    /// <para>
    /// ⚠ The words' styles too, though Avalonia 12.1.3 shows no difference without them: on 12.2.2 a style that gives the words
    /// room while they are shown then left them that much below their line (measured 2026-12-24).
    /// </para>
    /// </remarks>
    private static void StandOnTheBaseline(LinkInLine link)
    {
        (HyperlinkButton button, TextBlock words) = (link.Button, link.Words);
        button.ApplyStyling();
        button.ApplyTemplate();
        words.ApplyStyling();
        double above = button.Margin.Top + words.Margin.Top + words.Padding.Top;
        if (button.Presenter is { } around)
        {
            above += around.Margin.Top + around.BorderThickness.Top + around.Padding.Top;
        }

        SetBaselineOffset(button, above + words.TextLayout.Baseline);
    }

    /// <summary>Gives <paramref name="link"/> its automation id: the text's own, then the link's role.</summary>
    private void Identify(LinkInLine link) =>
        AutomationProperties.SetAutomationId(link.Button, AutomationProperties.GetAutomationId(this) + link.Role);

    private static void MarkIfVisited(LinkInLine link)
    {
        if (link.Address is { } address && Visited.Contains(address.AbsoluteUri))
        {
            link.Button.IsVisited = true;
            link.Button.Classes.Set(EditorClasses.Visited, true);
        }
    }

    /// <summary>A link of the line.</summary>
    /// <param name="Button">What is pressed.</param>
    /// <param name="Words">What the button shows.</param>
    /// <param name="Role">Its role in the line, with its address or its name.</param>
    /// <param name="Address">The address it opens, or null for a variable's.</param>
    private sealed record LinkInLine(HyperlinkButton Button, TextBlock Words, string Role, Uri? Address);
}
