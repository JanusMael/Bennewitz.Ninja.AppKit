using System.Reflection;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Themes;

/// <summary>
/// Guards the screen-reader names the package's helper, <see cref="EditorParts"/>, gives the parts of
/// control templates wherever they are, once <c>Themes/AccessibilityNames.axaml</c> has started it, for
/// the two kinds of gap measured through UIA on 2026-09-07.
/// <list type="number">
///   <item>
///   An interactive part with NO name. A <see cref="NumericUpDown"/>'s spinner buttons are
///   <c>RepeatButton</c>s whose content is a <c>PathIcon</c>, and Avalonia's
///   <c>ContentControlAutomationPeer</c> falls back to <c>Content?.ToString()</c> — so a screen
///   reader announced "Avalonia.Controls.PathIcon". Twelve such buttons across ClaudeForge, six
///   on OpenCodeForge's Essentials page alone.
///   </item>
///   <item>
///   A named control whose name is on the wrong element. <see cref="NumericUpDown"/> and
///   <see cref="AutoCompleteBox"/> hand focus to an inner <c>PART_TextBox</c> that had no name of
///   its own, so the name the view set sat on an element that never holds focus
///   (<c>HasKeyboardFocus</c> read True on the inner Edit, False on the named Spinner).
///   </item>
/// </list>
/// <para>
/// Why none of this can be a markup scan. ClaudeForge's
/// <c>AxamlAccessibilityCoverageTests</c> reads <c>Views/*.axaml</c> and flags any interactive
/// control without <c>AutomationProperties.Name</c>. It is blind to both gaps by construction:
/// the parts exist only inside control templates, so there is no element in any view to scan,
/// and the control that IS in the view reads as clean either way. The parts have to be built for
/// real and asked what they would announce, which is what happens below.
/// </para>
/// </summary>
public sealed class TemplatePartAutomationNameTests : IDisposable
{
    private static readonly string[] Parts =
        [NamedParts.SpinnerIncrease, NamedParts.SpinnerDecrease, NamedParts.NumericText, NamedParts.AutoCompleteText, NamedParts.ExpanderHeader];

    public TemplatePartAutomationNameTests()
    {
        WrapperStrings.ResetForTesting();
    }

    public static MatrixTheoryData<string, HostTheme> PartsAndThemes => new(Parts, Enum.GetValues<HostTheme>());

    public static MatrixTheoryData<string, HostTheme, HostsName> PartsAndHostsNames =>
        new(Parts, Enum.GetValues<HostTheme>(), Enum.GetValues<HostsName>());

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public void Dispose()
    {
        WrapperStrings.ResetForTesting();
    }

    /// <summary>Each part, in a host's control outside any row, has its name alone, the package's word or its control's name.</summary>
    [Theory]
    [MemberData(nameof(PartsAndThemes))]
    public Task Each_part_has_its_name_alone_outside_any_row(string part, HostTheme theme) =>
        Session.Dispatch(() => NamedParts.AssertIsNamed(part, theme), CancellationToken.None);

    /// <summary>A template applied anew names the part it writes, and takes back the name of the one before it.</summary>
    [Theory]
    [MemberData(nameof(PartsAndThemes))]
    public Task A_template_applied_anew_names_its_part_and_leaves_the_one_before_it_none(string part, HostTheme theme) =>
        Session.Dispatch(() => NamedParts.AssertIsNamedAnew(part, theme), CancellationToken.None);

    /// <summary>
    /// A name a host gives one of the parts itself is the one it keeps. The names were six styles in
    /// <c>Themes/AccessibilityNames.axaml</c>, which took its place.
    /// </summary>
    [Theory]
    [MemberData(nameof(PartsAndHostsNames))]
    public Task A_name_a_host_gives_a_part_is_the_one_it_keeps(string part, HostTheme theme, HostsName way) =>
        Session.Dispatch(() => NamedParts.AssertKeepsTheHosts(part, theme, way), CancellationToken.None);

    /// <summary>What a host's template calls by a part's name is that part only where it is of the part's type, and is named only there.</summary>
    [Fact]
    public Task What_a_host_s_template_calls_by_a_part_s_name_and_is_of_another_type_is_not_named() => Session.Dispatch(() =>
    {
        HostEditors.Start(HostTheme.Semi);
        Border another = new() { Name = "PART_IncreaseButton" };
        RepeatButton part = new() { Name = "PART_DecreaseButton" };
        NumericUpDown number = new()
        {
            Template = new FuncControlTemplate<NumericUpDown>(
                (_, scope) => new StackPanel { Children = { another.RegisterInNameScope(scope), part.RegisterInNameScope(scope) } }),
        };

        ShownContent.WhileShown([number], _ =>
            Assert.Equal((null, "[LabelSpinnerDecrease]"), (AutomationProperties.GetName(another), AutomationProperties.GetName(part))));
    }, CancellationToken.None);

    [Fact]
    public Task NumericUpDown_SpinnerButtons_AnnounceSomethingOtherThanTheirTypeName()
    {
        return Session.Dispatch(() =>
        {
            using SpinnerUnderTest subject = new();

            AssertAnnounces(subject.Increase, WrapperStrings.LabelSpinnerIncrease, "increase");
            AssertAnnounces(subject.Decrease, WrapperStrings.LabelSpinnerDecrease, "decrease");
        }, CancellationToken.None);
    }

    /// <summary>
    /// The element that takes keyboard focus inside a <see cref="NumericUpDown"/> is its
    /// inner <c>PART_TextBox</c>, not the correctly-named control the view declared — so
    /// the name has to reach the text box as well, or a screen-reader user lands on an
    /// unnamed edit field. Measured through UIA on 2026-09-07: <c>HasKeyboardFocus</c> read
    /// True on the inner Edit and False on the Spinner above it.
    /// </summary>
    [Fact]
    public Task NumericUpDown_FocusTarget_InheritsTheNameTheViewSet()
    {
        return Session.Dispatch(() =>
        {
            using SpinnerUnderTest subject = new();

            Assert.True(subject.Text.Focusable, "The inner PART_TextBox is not focusable, so this test is no longer about " +
                "the element that takes focus. Re-measure where focus lands before trusting it.");

            MessageAssert.Equal(SpinnerUnderTest.HostName, PeerName(subject.Text), $"A NumericUpDown named '{SpinnerUnderTest.HostName}' has an inner PART_TextBox " +
                $"that announces '{PeerName(subject.Text)}'. That text box is what takes focus, " +
                "so the view's name has to reach it: EditorParts hands it down as the control's " +
                "template is applied (InnerBox in Themes/EditorPartKind.cs).");
        }, CancellationToken.None);
    }

    /// <summary>
    /// Same defect, same fix, different control: an <see cref="AutoCompleteBox"/> surfaces
    /// as a named <c>ControlType.Group</c> and hands focus to its own inner
    /// <c>PART_TextBox</c>. Eight of them across ClaudeForge, including the Essentials
    /// model picker.
    /// </summary>
    [Fact]
    public Task AutoCompleteBox_FocusTarget_InheritsTheNameTheViewSet()
    {
        return Session.Dispatch(() =>
        {
            using AutoCompleteUnderTest subject = new();

            MessageAssert.Equal(AutoCompleteUnderTest.HostName, PeerName(subject.Text), $"An AutoCompleteBox named '{AutoCompleteUnderTest.HostName}' has an inner " +
                $"PART_TextBox that announces '{PeerName(subject.Text)}'. See InnerBox in " +
                "Themes/EditorPartKind.cs, by which EditorParts hands the name down.");
        }, CancellationToken.None);
    }

    /// <summary>
    /// Handing the host's name down must not invent one. A control whose view left
    /// <c>AutomationProperties.Name</c> unset has to stay unnamed, so the AXAML coverage
    /// guard still sees the gap instead of the helper papering over it.
    /// </summary>
    [Fact]
    public Task FocusTarget_OfAnUnnamedHost_StaysUnnamed()
    {
        return Session.Dispatch(() =>
        {
            using SpinnerUnderTest subject = new(nameTheHost: false);

            Assert.True(string.IsNullOrEmpty(PeerName(subject.Text)), $"A NumericUpDown with no AutomationProperties.Name produced an inner text box " +
                $"announcing '{PeerName(subject.Text)}'. EditorParts must hand down the host's name " +
                "and nothing else, or it hides a missing name from the AXAML guard.");
        }, CancellationToken.None);
    }

    /// <summary>
    /// The two directions must not resolve to one string. Kept separate from the test
    /// above because it asserts about the string surface rather than about the buttons:
    /// an up button and a down button that announce identically are no more usable than
    /// two unnamed ones, and the shortest path to that is a copy-paste in
    /// <c>WrapperStrings</c> or in a host's resolver.
    /// </summary>
    [Fact]
    public void SpinnerDirections_DoNotShareOneString()
    {
        MessageAssert.NotEqual(WrapperStrings.LabelSpinnerIncrease, WrapperStrings.LabelSpinnerDecrease, "Both spinner directions resolve to the same text, so a screen-reader user " +
            "cannot tell the up button from the down one.");
    }

    // ── Expander header (F10) ────────────────────────────────────────────────

    /// <summary>
    /// An <see cref="Expander"/> whose header is anything other than a plain string hands a
    /// screen reader its template's layout type. Measured through UIA on 2026-09-18 against the
    /// shipping build: <b>seven</b> buttons on the Environment page announcing
    /// <c>Avalonia.Controls.Grid</c>, with nothing to tell <c>ANTHROPIC · 41</c> from
    /// <c>OTEL · 37</c> (finding <c>F10</c>).
    /// <para>
    /// ⛔ The view was ALREADY doing its part — <c>PropertyEditorWrapper.axaml</c> sets
    /// <c>AutomationProperties.Name</c> on the Expander. The name simply sat on the wrong
    /// element: the Expander's own peer has it, while the thing that takes focus is the
    /// <c>ExpanderHeader</c> part, which computes its own name from its content.
    /// </para>
    /// </summary>
    [Fact]
    public Task Expander_HeaderPart_WithAComplexHeader_InheritsTheNameTheViewSet()
    {
        return Session.Dispatch(() =>
        {
            using ExpanderUnderTest subject = new(ExpanderUnderTest.HeaderKind.Complex);

            MessageAssert.Equal(ExpanderUnderTest.HostName, PeerName(subject.Header), $"An Expander named '{ExpanderUnderTest.HostName}' has an ExpanderHeader part " +
                $"announcing '{PeerName(subject.Header)}'. That part is what takes focus, so the " +
                "view's name has to reach it: EditorParts hands it down as the Expander's template " +
                "is applied (Expanding in Themes/EditorPartKind.cs).");
        }, CancellationToken.None);
    }

    /// <summary>
    /// ⚠ <b>This test's first draft asserted the opposite, and the measurement corrected it.</b>
    /// It claimed a plain <c>Header="..."</c> string already announced itself, so what names the header
    /// had to avoid overwriting a good fallback. It does not: the theme wraps the header in a Grid either
    /// way, so a string header announced <c>Avalonia.Controls.Grid</c> exactly like a complex one.
    /// <para>
    /// The real contract is simpler for it — every Expander shape needs its name handed down, not just
    /// the seven complex ones, and there is no fallback to protect.
    /// </para>
    /// </summary>
    [Fact]
    public Task Expander_HeaderPart_WithAStringHeader_AlsoInheritsTheHostsName()
    {
        return Session.Dispatch(() =>
        {
            using ExpanderUnderTest subject = new(ExpanderUnderTest.HeaderKind.StringWithHostName);

            MessageAssert.Equal(ExpanderUnderTest.HostName, PeerName(subject.Header), $"An Expander with Header=\"{ExpanderUnderTest.StringHeaderText}\" named " +
                $"'{ExpanderUnderTest.HostName}' has a header part announcing " +
                $"'{PeerName(subject.Header)}'. A string header is NOT a working fallback — the " +
                "template's Grid is the button's content whatever the header is.");
        }, CancellationToken.None);
    }

    /// <summary>
    /// ⛔ <b>The limit of what is handed down, asserted so it is not mistaken for coverage.</b> An
    /// Expander with no <c>AutomationProperties.Name</c> has none to hand down, and its header keeps
    /// the template's type-name fallback. The helper cannot fix that case: the header's own text never
    /// reaches the peer.
    /// <para>
    /// ⭐ What protects it is <c>ExpanderAutomationNameTests</c>, which requires every Expander in
    /// the solution's markup to declare a name — so no shipped Expander takes this path. That is
    /// the pair: the helper hands down a name that exists, the markup guard ensures one exists.
    /// </para>
    /// <para>
    /// ⓘ Deliberately NOT the same assertion as
    /// <see cref="FocusTarget_OfAnUnnamedHost_StaysUnnamed"/>, which can require empty because a
    /// bare <c>TextBox</c> peer has no content to fall back to. Asserting empty here would fail
    /// for a reason that has nothing to do with the helper.
    /// </para>
    /// </summary>
    [Fact]
    public Task Expander_HeaderPart_OfAnUnnamedHost_IsNotGivenAnInventedName()
    {
        return Session.Dispatch(() =>
        {
            using ExpanderUnderTest subject = new(ExpanderUnderTest.HeaderKind.ComplexNoHostName);

            MessageAssert.NotEqual(ExpanderUnderTest.HostName, PeerName(subject.Header), "An unnamed Expander's header part picked up another Expander's name, which means " +
                "it follows the wrong control.");

            Assert.True(string.IsNullOrEmpty(PeerName(subject.Header))
                || PeerName(subject.Header)!.StartsWith("Avalonia.", StringComparison.Ordinal), $"An unnamed Expander's header part announces '{PeerName(subject.Header)}'. That " +
                "is neither the untouched template fallback nor nothing, so something is " +
                "inventing a name — check what else names this part before trusting it.");
        }, CancellationToken.None);
    }

    /// <summary>
    /// A <b>named</b> Expander's header must never announce a framework type name, whatever shape
    /// its header takes. Broader than the two tests above on purpose: this is the shape <c>F10</c>
    /// took and the shape the <c>PathIcon</c> case took before it, so a third header shape added
    /// later fails here rather than shipping silently.
    /// <para>
    /// ⚠ Restricted to the named kinds, because those are the ones that ship —
    /// <c>ExpanderAutomationNameTests</c> is what makes that true, and the unnamed case has its
    /// own test above stating exactly why the helper cannot reach it.
    /// </para>
    /// </summary>
    [Fact]
    public Task Expander_HeaderPart_OfANamedHost_NeverAnnouncesAFrameworkTypeName()
    {
        return Session.Dispatch(() =>
        {
            ExpanderUnderTest.HeaderKind[] named =
            [
                ExpanderUnderTest.HeaderKind.Complex,
                ExpanderUnderTest.HeaderKind.StringWithHostName,
            ];

            foreach (ExpanderUnderTest.HeaderKind kind in named)
            {
                using ExpanderUnderTest subject = new(kind);
                string? announced = PeerName(subject.Header);

                Assert.False(announced is not null && announced.StartsWith("Avalonia.", StringComparison.Ordinal), $"With header kind {kind} the Expander's header part announces '{announced}' — " +
                    "a type name rather than words, which is finding F10 exactly.");
            }
        }, CancellationToken.None);
    }

    // ── Assertions ───────────────────────────────────────────────────────────

    private static void AssertAnnounces(RepeatButton button, string expected, string direction)
    {
        // What UIA actually reads. Going through the peer rather than reading the
        // attached property directly is the point of the test: the type-name fallback
        // lives in the peer, so only the peer can show it is gone.
        string? announced = PeerName(button);

        Assert.False(string.IsNullOrWhiteSpace(announced), $"The {direction} button of a NumericUpDown announces nothing. EditorParts is what " +
            "names it, once Themes/AccessibilityNames.axaml has started it; check that " +
            "SemiBundle.axaml still includes Editors.axaml, that Editors.axaml still includes that " +
            "file, and that EditorPartKind still finds the part by its type and its name.");

        string? contentTypeName = button.Content?.GetType().FullName;
        MessageAssert.NotEqual(contentTypeName, announced, $"The {direction} button of a NumericUpDown announces '{announced}' — the " +
            "ToString() of its own content. That is Avalonia's ContentControlAutomationPeer " +
            "fallback firing because nothing set AutomationProperties.Name, which is the exact " +
            "defect EditorParts exists to fix.");

        Assert.False(announced!.StartsWith("Avalonia.", StringComparison.Ordinal), $"The {direction} button of a NumericUpDown announces '{announced}', which is a " +
            "type name rather than words. See Raise and Lower in Themes/EditorPartKind.cs.");

        // Pins the mechanism, not just the outcome: the text came from this library's
        // localisable string surface, so a host that wires WrapperStrings.Resolver
        // translates it along with the rest of the chrome.
        //
        // This compares a value read NOW against one EditorParts read as it gave the name,
        // when the control's template was applied. A test here that reassigns
        // WrapperStrings.Resolver puts it back when it ends (WrapperStrings.ResetForTesting),
        // or this comparison turns into a false failure.
        MessageAssert.Equal(expected, announced, $"The {direction} button announces '{announced}' rather than the " +
            $"WrapperStrings value '{expected}'. Something other than EditorParts is naming it, " +
            "so the name will not localise.");
    }

    private static string? PeerName(Control control)
    {
        return ControlAutomationPeer.CreatePeerForElement(control).GetName();
    }

    // ── The subject ──────────────────────────────────────────────────────────

    /// <summary>
    /// A shown <see cref="Window"/> hosting one templated <see cref="NumericUpDown"/>,
    /// with its two spinner buttons located.
    /// <para>
    /// Every step asserts its own premise. A template whose parts get renamed, or one that
    /// stops drawing a <see cref="ButtonSpinner"/> at all, must fail loudly here rather
    /// than hand the test above an empty set to pass over — the failure mode where a
    /// green run means "found nothing to check".
    /// </para>
    /// </summary>
    private sealed class SpinnerUnderTest : IDisposable
    {
        /// <summary>Stands in for the card title a view binds, e.g. "Max Output Tokens".</summary>
        internal const string HostName = "Host control name";

        private readonly Window _window;

        internal SpinnerUnderTest(bool nameTheHost = true)
        {
            NumericUpDown numeric = new() { Value = 1, Width = 200 };
            if (nameTheHost)
            {
                AutomationProperties.SetName(numeric, HostName);
            }

            _window = new Window { Width = 400, Height = 200, Content = numeric };
            _window.Show();

            // A premise assertion below throws before the caller's `using` binds, so the
            // window would stay open on the shared headless session and follow the failure
            // into every later test in this assembly. Close it here instead.
            try
            {
                List<ButtonSpinner> spinners = numeric.GetVisualDescendants()
                                                      .OfType<ButtonSpinner>()
                                                      .ToList();
                MessageAssert.Equal(1, spinners.Count, $"Expected a templated NumericUpDown to contain exactly one ButtonSpinner, " +
                    $"found {spinners.Count}. Either the theme bundle did not load (HeadlessTestApp) " +
                    "or the NumericUpDown template no longer draws a ButtonSpinner — in which case " +
                    "this whole test is looking at the wrong control and its result means nothing.");

                Increase = FindRepeatButton(spinners[0], "PART_IncreaseButton");
                Decrease = FindRepeatButton(spinners[0], "PART_DecreaseButton");

                // Scoped to the NumericUpDown, not to the ButtonSpinner: PART_TextBox renders
                // inside the spinner but belongs to the NumericUpDown's own template, and
                // EditorPartKind has to agree with that. FindTextBoxPart asserts it.
                Text = FindTextBoxPart(numeric);
            }
            catch
            {
                _window.Close();
                throw;
            }
        }

        internal RepeatButton Increase { get; }

        internal RepeatButton Decrease { get; }

        internal TextBox Text { get; }

        public void Dispose()
        {
            _window.Close();
        }

        private static RepeatButton FindRepeatButton(ButtonSpinner spinner, string partName)
        {
            List<RepeatButton> matches = spinner.GetVisualDescendants()
                                                .OfType<RepeatButton>()
                                                .Where(b => string.Equals(b.Name, partName, StringComparison.Ordinal))
                                                .ToList();

            MessageAssert.Equal(1, matches.Count, $"Expected exactly one RepeatButton named '{partName}' in the ButtonSpinner " +
                $"template, found {matches.Count}. The theme renamed or dropped the part, which " +
                "means EditorPartKind no longer finds it either — the buttons are back to " +
                "announcing their type name. Update both.");

            return matches[0];
        }
    }

    /// <summary>
    /// A shown <see cref="Window"/> hosting one templated <see cref="AutoCompleteBox"/>, with
    /// its inner text box located. Same premise discipline as <see cref="SpinnerUnderTest"/>.
    /// </summary>
    private sealed class AutoCompleteUnderTest : IDisposable
    {
        internal const string HostName = "Picker control name";

        private readonly Window _window;

        internal AutoCompleteUnderTest()
        {
            AutoCompleteBox box = new() { Width = 200 };
            AutomationProperties.SetName(box, HostName);
            _window = new Window { Width = 400, Height = 200, Content = box };
            _window.Show();

            try
            {
                Text = FindTextBoxPart(box);
            }
            catch
            {
                _window.Close();
                throw;
            }
        }

        internal TextBox Text { get; }

        public void Dispose()
        {
            _window.Close();
        }
    }

    /// <summary>
    /// A shown <see cref="Window"/> hosting one templated <see cref="Expander"/>, with its
    /// header part located. Same premise discipline as <see cref="SpinnerUnderTest"/>.
    /// </summary>
    private sealed class ExpanderUnderTest : IDisposable
    {
        /// <summary>Stands in for a category title a view binds, e.g. "ANTHROPIC · 41".</summary>
        internal const string HostName = "ANTHROPIC group";

        /// <summary>A header that is already words, so its content fallback is usable.</summary>
        internal const string StringHeaderText = "Advanced fields";

        private readonly Window _window;

        internal ExpanderUnderTest(HeaderKind kind)
        {
            Expander expander = new() { Width = 300 };

            switch (kind)
            {
                case HeaderKind.Complex:
                    // What the env categories do: a styled TextBlock, not a string. The peer's
                    // content fallback then reaches the template's layout panel.
                    expander.Header = new TextBlock { Text = "ANTHROPIC · 41" };
                    AutomationProperties.SetName(expander, HostName);
                    break;
                case HeaderKind.StringWithHostName:
                    expander.Header = StringHeaderText;
                    AutomationProperties.SetName(expander, HostName);
                    break;
                case HeaderKind.ComplexNoHostName:
                    // The uncovered corner: complex header AND no name. Nothing can produce
                    // words here, but it must still not produce a TYPE name.
                    expander.Header = new TextBlock { Text = "Untitled" };
                    break;
            }

            _window = new Window { Width = 400, Height = 200, Content = expander };
            _window.Show();

            try
            {
                Header = FindHeaderPart(expander);
            }
            catch
            {
                _window.Close();
                throw;
            }
        }

        /// <summary>The three header shapes that behave differently.</summary>
        internal enum HeaderKind
        {
            Complex,
            StringWithHostName,
            ComplexNoHostName,
        }

        internal ToggleButton Header { get; }

        public void Dispose()
        {
            _window.Close();
        }

        /// <summary>
        /// ⚠ <b><see cref="ToggleButton"/>, not <see cref="Button"/>.</b> A UIA walk reports this
        /// element as <c>Button</c> — that is the peer's answer, not the element's — and a part
        /// looked for as the walk reports it is found nowhere, builds clean, and is silently left
        /// unnamed. The theme's own <c>ExpanderHeaderToggleButtonTheme</c> is the fact.
        /// </summary>
        private static ToggleButton FindHeaderPart(Expander host)
        {
            List<ToggleButton> matches = host.GetVisualDescendants()
                                             .OfType<ToggleButton>()
                                             .Where(t => string.Equals(t.Name, "ExpanderHeader", StringComparison.Ordinal)
                                                         && ReferenceEquals(t.TemplatedParent, host))
                                             .ToList();

            MessageAssert.Equal(1, matches.Count, $"Expected exactly one ToggleButton named 'ExpanderHeader' templated by the " +
                $"Expander, found {matches.Count}. Either the theme renamed the part or it moved " +
                "into a nested template — either way EditorPartKind no longer finds it and the " +
                "header is back to announcing its layout type.");

            return matches[0];
        }
    }

    /// <summary>
    /// The single <c>PART_TextBox</c> whose <c>TemplatedParent</c> is
    /// <paramref name="host"/> — the part <see cref="EditorParts"/> looks for in the host's own
    /// template.
    /// <para>
    /// Asserting on <c>TemplatedParent</c> rather than just the name is what keeps the
    /// helper and the test from drifting apart: a part that moved into a nested control's
    /// template would still be findable by name, and the helper would silently stop finding
    /// it while a name-only search kept passing.
    /// </para>
    /// </summary>
    private static TextBox FindTextBoxPart(Control host)
    {
        List<TextBox> matches = host.GetVisualDescendants()
                                    .OfType<TextBox>()
                                    .Where(t => string.Equals(t.Name, "PART_TextBox", StringComparison.Ordinal)
                                                && ReferenceEquals(t.TemplatedParent, host))
                                    .ToList();

        MessageAssert.Equal(1, matches.Count, $"Expected exactly one TextBox named 'PART_TextBox' templated by " +
            $"{host.GetType().Name}, found {matches.Count}. Either the template renamed the part " +
            "or it now belongs to a nested control's template — either way EditorParts no longer " +
            "finds the element that takes focus, and EditorPartKind has to list it under whatever " +
            "the new TemplatedParent is.");

        return matches[0];
    }
}
