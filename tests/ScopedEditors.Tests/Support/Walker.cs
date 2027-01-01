using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Localization;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests;

/// <summary>Whose an interactive control in a view is, which says what the package owes it.</summary>
internal enum Whose
{
    /// <summary>The package's own, which its markup or its code makes.</summary>
    Package,

    /// <summary>A theme's, which a control template writes in a control of the package's or in a property's row.</summary>
    Theme,

    /// <summary>The host's, or a theme's in a control of the host's outside any row: passed over.</summary>
    Host,

    /// <summary>A standard control's, which its own code builds, as a calendar's does its days: passed over.</summary>
    Standard,
}

/// <summary>An interactive control, as a walk read it.</summary>
/// <param name="Whose">Whose it is.</param>
/// <param name="Type">Its type.</param>
/// <param name="Where">What a failure calls it.</param>
/// <param name="Id">The automation id set on it. Its peer would give its name where it has none.</param>
/// <param name="Name">The name its peer reports, or null where that is only its content's type, given for want of one.</param>
/// <param name="Tip">The text of the tooltip shown over it: its own or, where it stands for its control and has none, its control's.</param>
/// <param name="IsOfAScrollBar">Whether it is a scroll bar or a part of one, which shows no tooltip.</param>
internal sealed record Found(Whose Whose, string Type, string Where, string? Id, string? Name, string? Tip, bool IsOfAScrollBar)
{
    /// <summary>Whether its name is the text it shows, which is its giver's and may hold any character.</summary>
    internal bool IsNamedByItsText => Type == nameof(SelectableTextBlock);
}

/// <summary>A text that holds a symbol, and what is wrong with how a screen reader meets it, if anything is.</summary>
internal sealed record Glyph(string Text, string? Wrong);

/// <summary>What a view says somewhere, and where.</summary>
internal sealed record Said(string Where, string Text);

/// <summary>What a walk found in a view, and what the view says of itself, as text alone.</summary>
internal sealed record Walk
{
    /// <summary>The theme it was shown under, as its application's styles tell it.</summary>
    internal required HostTheme Theme { get; init; }

    /// <summary>The ids of the package's own controls the view has, as <see cref="Scene.Ids"/> gives them.</summary>
    internal required string[] Ids { get; init; }

    /// <summary>How many parts of a theme's it has that the package answers for, as <see cref="Scene.Parts"/> gives it.</summary>
    internal required int Parts { get; init; }

    /// <summary>The words it was given, as <see cref="Scene.Given"/> gives them.</summary>
    internal required string[] Given { get; init; }

    /// <summary>How many interactive controls a host built in it.</summary>
    internal required int Hosts { get; init; }

    /// <summary>Every interactive control in it.</summary>
    internal required Found[] Found { get; init; }

    /// <summary>The id of each interactive control it hides, as an enumeration's other input, which a walk reads nothing else of.</summary>
    internal required string[] Hidden { get; init; }

    /// <summary>How many context flyouts of a theme's it has, which are passed over.</summary>
    internal required int ThemesFlyouts { get; init; }

    /// <summary>Every text in it that holds a symbol.</summary>
    internal required Glyph[] Glyphs { get; init; }

    /// <summary>Every word the package answers for in it, and every word beside them that is not passed over.</summary>
    internal required Said[] Says { get; init; }

    /// <summary>The controls the package answers for.</summary>
    internal Found[] Answered => [.. Found.Where(found => found.Whose is Whose.Package or Whose.Theme)];

    /// <summary>Those of <paramref name="whose"/>.</summary>
    internal Found[] Of(Whose whose) => [.. Found.Where(found => found.Whose == whose)];
}

/// <summary>
/// Walks each view of <see cref="Scenes"/> as a person and a screen reader may meet it: each part a theme hides in it shown,
/// each popup opened, and each menu, flyout and tooltip reached (<c>plans/00010</c>, decision 14).
/// </summary>
/// <remarks>
/// <para>
/// A view is walked once under each theme, and the tests of every rule read that walk, so a walk keeps text alone and no
/// control. Its words are those of a host whose resolver marks each key, as <see cref="WrapperStringsTests.Marker"/> does.
/// </para>
/// <para>
/// ⚠ A control is told by who made it and never by what it lacks: a part a theme writes has a templated parent, one a standard
/// control's code builds lies in a part of its control's template, the host's are those the view was built with, and what is
/// left is the package's. So a control the package gains is answered for the day it is added, and one that loses its name or
/// its id is not taken for another's.
/// </para>
/// </remarks>
internal static class Walker
{
    private static readonly ConcurrentDictionary<(HostTheme Theme, string View), Task<Walk>> Walks = new();

    /// <summary>The walk of the view called <paramref name="view"/> under <paramref name="theme"/>.</summary>
    internal static Task<Walk> Of(HostTheme theme, string view) =>
        Walks.GetOrAdd(
            (theme, view),
            static at => HeadlessUnitTestSession.GetOrStartForAssembly(typeof(Walker).Assembly)
                                                .Dispatch(() => Read(at.Theme, theme => Scenes.Build(at.View, theme)), CancellationToken.None));

    /// <summary>Walks the view <paramref name="build"/> gives, in the application of the dispatch it is called in.</summary>
    internal static Walk Read(HostTheme theme, Func<HostTheme, Scene> build)
    {
        try
        {
            HostEditors.Start(theme);
            WrapperStrings.Resolver = WrapperStringsTests.Marker;
            Scene view = build(theme);
            Walk? walk = null;
            ShownContent.WhileShown(view.Shown, _ => walk = new Reading(view).Read());
            return walk!;
        }
        finally
        {
            WrapperStrings.ResetForTesting();
        }
    }

    /// <summary>
    /// Whether <paramref name="text"/> holds a character a screen reader reads by its own name, as "white heavy check mark": one
    /// of Unicode's symbols that is neither a currency's nor a letter's modifier, and no mathematical one a keyboard types.
    /// </summary>
    internal static bool HoldsASymbol(string text) => text.EnumerateRunes().Any(IsASymbol);

    /// <summary>The characters of <paramref name="text"/> that are none.</summary>
    internal static string WithoutSymbols(string text) => string.Concat(text.EnumerateRunes().Where(rune => !IsASymbol(rune) && rune.Value != Inline));

    /// <summary>What a text block's text holds in the place of each control in its line, itself a symbol.</summary>
    private const int Inline = 0xFFFC;

    private static bool IsASymbol(Rune rune) =>
        rune.Value != Inline &&
        (Rune.GetUnicodeCategory(rune) == UnicodeCategory.OtherSymbol || (Rune.GetUnicodeCategory(rune) == UnicodeCategory.MathSymbol && !rune.IsAscii));

    /// <summary>One walk of a view that is shown.</summary>
    private sealed class Reading(Scene view)
    {
        private readonly HashSet<Control> _hosts = [.. view.Hosts];
        private int _themesFlyouts;

        internal Walk Read()
        {
            foreach (Control shown in view.Shown)
            {
                // What a host's editor holds opens its popups in ways of its own.
                if (view.IsARow)
                {
                    StandardControls.ShowEach(shown);
                }
                else
                {
                    ThemeParts.ShowEach(shown);
                }
            }

            view.Focused?.Focus();
            Dispatcher.UIThread.RunJobs();

            // What the view hides is not met, and only its id is read, which no other control may have. A part a theme hides, or its
            // control's own code, as a track does its thumb while nothing scrolls, is met as soon as that changes.
            Control[] held = [.. Reach()];
            Control[] met = [.. held.Where(control => control.GetSelfAndVisualAncestors().OfType<Control>().All(above => above.IsVisible || IsAPart(above)))];
            return new Walk
            {
                Theme = Application.Current!.Styles.OfType<FluentTheme>().Any() ? HostTheme.Fluent : HostTheme.Semi,
                Ids = view.Ids,
                Parts = view.Parts,
                Given = view.Given,
                Hosts = _hosts.Count(IsInteractive),
                Found = [.. met.Where(IsInteractive).Select(Describe)],
                Hidden = [.. held.Except(met).Where(IsInteractive).Select(control => $"{AutomationProperties.GetAutomationId(control)}").Where(id => id.Length > 0)],
                ThemesFlyouts = _themesFlyouts,
                Glyphs = [.. met.OfType<TextBlock>().Where(text => text is not SelectableTextBlock && HoldsASymbol(TextOf(text))).Select(ReadGlyph)],
                Says = [.. met.SelectMany(SaidBy).Where(said => !string.IsNullOrWhiteSpace(said.Text))],
            };
        }

        // -----------------------------------------------------------------------
        // Reaching them
        // -----------------------------------------------------------------------

        /// <summary>
        /// Every control a person may meet in the view, in no order a test may rely on. A menu is opened as it is come upon and
        /// left open, since it is styled, and so named, only while it is.
        /// </summary>
        private IEnumerable<Control> Reach()
        {
            HashSet<Control> met = [];
            Queue<Control> roots = new(view.Shown);
            while (roots.TryDequeue(out Control? root))
            {
                // A tooltip that is not open has no template applied: what it holds is its logical tree's alone.
                foreach (Control control in ThemeParts.Under(root).Concat(root.GetLogicalDescendants().OfType<Control>()).ToArray())
                {
                    if (!met.Add(control))
                    {
                        continue;
                    }

                    foreach (Control held in HeldBeside(control))
                    {
                        roots.Enqueue(held);
                    }
                }
            }

            return met;
        }

        /// <summary>What <paramref name="control"/> shows outside its own tree: its menu, its flyouts and a tooltip that is a control.</summary>
        private IEnumerable<Control> HeldBeside(Control control)
        {
            if (control.ContextMenu is { } menu)
            {
                menu.Open(control);
                Dispatcher.UIThread.RunJobs();
                ThemeParts.ShowPartsOf(menu);
                yield return menu;
            }

            if (control.ContextFlyout is { } context && !IsThePackages(context))
            {
                // The package sets none but of classes of its own, so this one is a theme's: its words and its ids are the theme's.
                _themesFlyouts++;
            }

            FlyoutBase?[] flyouts = [control.ContextFlyout, FlyoutBase.GetAttachedFlyout(control), (control as Button)?.Flyout, (control as SplitButton)?.Flyout];
            foreach (FlyoutBase flyout in flyouts.OfType<FlyoutBase>().Where(IsThePackages))
            {
                flyout.ShowAt(control);
                Dispatcher.UIThread.RunJobs();
                Control shown = Assert.IsAssignableFrom<PopupFlyoutBase>(flyout).Popup.Child!;
                ThemeParts.ShowPartsOf(shown);
                yield return shown;
            }

            if (ToolTip.GetTip(control) is Control tip)
            {
                yield return tip;
            }
        }

        /// <summary>Whether <paramref name="flyout"/> is of a class the package declares, or of one of these tests', which stand in for it.</summary>
        private static bool IsThePackages(FlyoutBase flyout) =>
            flyout.GetType().Assembly == typeof(PropertyEditorWrapper).Assembly || flyout.GetType().Assembly == typeof(Walker).Assembly;

        /// <summary>
        /// Whether a person acts on <paramref name="control"/>: one of the types AppServices' walker counts, a scroll bar or a
        /// thumb, or what is given a hand for its cursor, a text, a panel, a border or an icon, which is pressed as a button is.
        /// </summary>
        /// <remarks>
        /// ⚠ A cursor is inherited, into a popup too, so what a control with a hand shows has that hand: what is pressed is the one it
        /// is set on. A theme gives a hand to controls of other types than those counted here, as the items a combo box lists, whose
        /// control is met itself, so a control with a template counts by its type alone; and what is in a button is the button's.
        /// </remarks>
        private static bool IsInteractive(Control control) =>
            ThemeParts.IsInteractive(control) ||
            (control is not TemplatedControl or PathIcon &&
             control.IsSet(InputElement.CursorProperty) &&
             control.Cursor?.ToString() == nameof(StandardCursorType.Hand) &&
             control.FindAncestorOfType<Button>() is null);

        // -----------------------------------------------------------------------
        // Reading one
        // -----------------------------------------------------------------------

        private Found Describe(Control control) =>
            new(
                WhoseIs(control),
                control.GetType().Name,
                $"{control.GetType().Name} '{control.Name}' #{AutomationProperties.GetAutomationId(control)} in {control.TemplatedParent?.GetType().Name ?? control.GetLogicalParent()?.GetType().Name}",
                AutomationProperties.GetAutomationId(control),
                NameOf(control),
                TipOver(control),
                control is ScrollBar || control.TemplatedParent is ScrollBar);

        /// <summary>
        /// The name <paramref name="control"/>'s peer reports, or null where nothing named it and the peer gives its content's
        /// type, as "Avalonia.Controls.PathIcon" for a button a theme draws as an icon alone.
        /// </summary>
        private static string? NameOf(Control control)
        {
            string? name = ShownContent.PeerName(control);
            return control is ContentControl { Content: { } content } && name == content.GetType().ToString() ? null : name;
        }

        /// <summary>The control whose template, or a style of Fluent's, wrote <paramref name="control"/>, or null where neither did.</summary>
        private static Control? WriterOf(Control control) => control.TemplatedParent as Control ?? ThemeParts.BoxFluentPutIn(control);

        private static bool IsAPart(Control control) => WriterOf(control) is not null;

        private Whose WhoseIs(Control control)
        {
            if (_hosts.Contains(control))
            {
                return Whose.Host;
            }

            Control written = control;
            while (WriterOf(written) is { } writer)
            {
                written = writer;
            }

            if (written != control)
            {
                return _hosts.Contains(written) && !view.IsARow ? Whose.Host : Whose.Theme;
            }

            return control.GetLogicalParent() is Control { TemplatedParent: not null } ? Whose.Standard : Whose.Package;
        }

        /// <summary>
        /// The tooltip a person sees over <paramref name="control"/>. A part with none shows the one of the control it stands for,
        /// which is told by its name: a part that has lost its own is read by another.
        /// </summary>
        private static string? TipOver(Control control)
        {
            if (TipOf(control) is { } own)
            {
                return own;
            }

            return control.TemplatedParent is Control owner && AutomationProperties.GetName(owner) is { Length: > 0 } name && name == ShownContent.PeerName(control)
                ? TipOf(owner)
                : null;
        }

        /// <summary>
        /// The text of <paramref name="control"/>'s own tooltip: a text, or those in a control. A value of any other type is null, though
        /// a person sees the name of its type: the package sets none, and one that a template presents would need that shown first.
        /// </summary>
        private static string? TipOf(Control control) => ToolTip.GetTip(control) switch
        {
            string text => text,
            Control shown => string.Join(' ', shown.GetSelfAndLogicalDescendants().OfType<TextBlock>().Select(TextOf)),
            var _ => null,
        };

        /// <summary>
        /// <paramref name="glyph"/>, and what is wrong with it: a glyph is drawn and read by nothing, and the name of what it is in,
        /// or of what is in that, is read in its place: a word, since a symbol there is read by its own name too.
        /// </summary>
        private static Glyph ReadGlyph(TextBlock glyph)
        {
            string text = TextOf(glyph);
            if (ControlAutomationPeer.CreatePeerForElement(glyph).IsControlElement())
            {
                return new Glyph(text, "a view holds it, so a screen reader reads the symbol's own name");
            }

            Control? named = glyph.GetVisualAncestors().OfType<Control>().FirstOrDefault(above => !string.IsNullOrWhiteSpace(AutomationProperties.GetName(above)));
            if (named is null)
            {
                return new Glyph(text, "nothing it is in has a name");
            }

            string word = AutomationProperties.GetName(named)!;
            if (HoldsASymbol(word))
            {
                return new Glyph(text, $"its word, {word}, holds a symbol itself");
            }

            bool isRead = ShownContent.Peers(named)
                                      .Where(peer => peer.IsContentElement() && peer.IsControlElement())
                                      .Any(peer => peer.GetName() == word || peer.GetHelpText()?.Contains(word, StringComparison.Ordinal) == true);
            return new Glyph(text, isRead ? null : $"its word, {word}, is on a {named.GetType().Name} and on nothing the content view holds");
        }

        // -----------------------------------------------------------------------
        // What it says
        // -----------------------------------------------------------------------

        /// <summary>
        /// The words of <paramref name="control"/>: those a screen reader reads, where it meets the control, and those a person
        /// sees. In a host's editor only a theme's parts have any the package answers for, and what is passed over has none.
        /// </summary>
        private IEnumerable<Said> SaidBy(Control control)
        {
            // What only shows something is the host's where it is in a control of the host's, as a cell is in its grid.
            bool isInteractive = IsInteractive(control);
            Control? of = isInteractive ? control : control.GetVisualAncestors().OfType<Control>().FirstOrDefault(above => _hosts.Contains(above) || IsInteractive(above));
            if ((of is not null && WhoseIs(of) is Whose.Host or Whose.Standard) || (!isInteractive && view.IsARow))
            {
                yield break;
            }

            string where = $"{control.GetType().Name} '{control.Name}' #{AutomationProperties.GetAutomationId(control)}";
            AutomationPeer peer = ControlAutomationPeer.CreatePeerForElement(control);
            if (isInteractive || peer.IsControlElement())
            {
                yield return new Said($"the name of {where}", peer.GetName());
                yield return new Said($"the help text of {where}", peer.GetHelpText() ?? "");
                yield return new Said($"the item type of {where}", peer.GetItemType() ?? "");
                yield return new Said($"the item status of {where}", peer.GetItemStatus() ?? "");
            }

            yield return new Said($"the tooltip of {where}", ToolTip.GetTip(control) as string ?? "");
            if (view.IsARow)
            {
                yield break;
            }

            yield return new Said($"the text of {where}", control is TextBlock text ? TextOf(text) : "");
            yield return new Said($"the content of {where}", (control as ContentControl)?.Content as string ?? "");
        }

        private static string TextOf(TextBlock block) => block.Inlines?.Text ?? block.Text ?? "";
    }
}
