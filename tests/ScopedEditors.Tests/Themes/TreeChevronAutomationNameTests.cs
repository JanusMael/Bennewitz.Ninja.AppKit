using System.Reflection;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Themes;

/// <summary>
/// Guards the <c>TreeViewItem</c> expand/collapse chevron's screen-reader name — finding
/// <c>F6</c>, where <c>scripts/Audit-Accessibility.ps1</c> found 26 unnamed chevrons in the
/// navigation tree, each reaching a reader as a bare "button".
/// </summary>
/// <remarks>
/// <para>
/// ⛔ <b>Only a runtime test can see this.</b> The chevron is supplied by the consumed theme's
/// <c>TreeViewItem</c> template, so no view declares it, nothing in markup can carry an
/// <c>AutomationProperties.Name</c> for it, and the repo-wide AXAML accessibility scan has no
/// element to flag. The name is given by the package's helper, <see cref="EditorParts"/>, as the
/// item's template is applied, and only the automation peer can show that it arrived.
/// </para>
/// <para>
/// ⭐ <b><see cref="ThePremiseHolds_TheChevronIsTheOnlyExpandCollapseAffordance"/> pins the
/// REASONING, not just the behaviour.</b> The obvious alternative fix was to hide the chevron with
/// <c>AccessibilityView="Raw"</c>, on the stated grounds that the <c>TreeViewItem</c> already
/// exposes an ExpandCollapse pattern and the chevron merely duplicates it. Measured, that is false
/// on this Avalonia: <c>TreeViewItemAutomationPeer</c> offers <c>IScrollProvider</c> and
/// <c>ISelectionItemProvider</c> only, while the chevron's <c>ToggleButtonAutomationPeer</c>
/// carries <c>IToggleProvider</c> — the ONLY programmatic expand/collapse affordance in the tree.
/// Hiding it would have removed the affordance rather than a duplicate. If a later Avalonia adds
/// ExpandCollapse to the item, that test reddens and the choice gets made again on the new facts
/// instead of being inherited.
/// </para>
/// <para>
/// ⚠ <b>The part is a <see cref="ToggleButton"/>, though UIA reports its control type as
/// Button.</b> That is the peer's answer, not the element's, and a part looked for as a UIA dump
/// reports it is found nowhere, silently.
/// </para>
/// </remarks>
public sealed class TreeChevronAutomationNameTests : IDisposable
{
    private const string ChevronPart = "PART_ExpandCollapseChevron";

    public TreeChevronAutomationNameTests()
    {
        WrapperStrings.ResetForTesting();
    }

    public static TheoryData<HostTheme> Themes => [HostTheme.Semi, HostTheme.Fluent];

    public static MatrixTheoryData<HostTheme, HostsName> HostsNames => new(Enum.GetValues<HostTheme>(), Enum.GetValues<HostsName>());

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public void Dispose()
    {
        WrapperStrings.ResetForTesting();
    }

    /// <summary>The chevron, in a host's tree outside any row, has the package's word for its name, and nothing else.</summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task The_chevron_has_its_name_alone_outside_any_row(HostTheme theme) =>
        Session.Dispatch(() => NamedParts.AssertIsNamed(NamedParts.TreeChevron, theme), CancellationToken.None);

    /// <summary>A template applied anew names the chevron it writes, and takes back the name of the one before it.</summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_template_applied_anew_names_its_chevron_and_leaves_the_one_before_it_none(HostTheme theme) =>
        Session.Dispatch(() => NamedParts.AssertIsNamedAnew(NamedParts.TreeChevron, theme), CancellationToken.None);

    /// <summary>
    /// A name a host gives the chevron itself is the one it keeps. The name was a style in
    /// <c>Themes/AccessibilityNames.axaml</c>, which took its place.
    /// </summary>
    [Theory]
    [MemberData(nameof(HostsNames))]
    public Task A_name_a_host_gives_the_chevron_is_the_one_it_keeps(HostTheme theme, HostsName way) =>
        Session.Dispatch(() => NamedParts.AssertKeepsTheHosts(NamedParts.TreeChevron, theme, way), CancellationToken.None);

    [Fact]
    public Task TheChevronAnnouncesItsName() => Session.Dispatch(() =>
    {
        using TreeUnderTest tree = new();

        string? name = ControlAutomationPeer.CreatePeerForElement(tree.Chevron).GetName();

        MessageAssert.Equal(WrapperStrings.LabelExpandCollapse, name, $"the expand/collapse chevron announces '{name}'. A screen reader reaches one of these "
            + "per expandable node in the navigation tree — 26 of them when F6 was measured — and "
            + "with no name each is read out as a bare \"button\". The name comes from EditorParts, "
            + "which Themes/AccessibilityNames.axaml starts; check the bundle include and the part's "
            + "TYPE in EditorPartKind, which is ToggleButton and not Button.");
    }, CancellationToken.None);

    /// <summary>
    /// The reason the chevron is named rather than hidden. Stated as an assertion so it can be
    /// refuted by a future Avalonia rather than quietly outliving its evidence.
    /// </summary>
    [Fact]
    public Task ThePremiseHolds_TheChevronIsTheOnlyExpandCollapseAffordance() => Session.Dispatch(() =>
    {
        using TreeUnderTest tree = new();

        AutomationPeer itemPeer = ControlAutomationPeer.CreatePeerForElement(tree.Item);
        AutomationPeer chevronPeer = ControlAutomationPeer.CreatePeerForElement(tree.Chevron);

        MessageAssert.Null(itemPeer.GetProvider<IExpandCollapseProvider>(), "the TreeViewItem now exposes an ExpandCollapse pattern. That changes the F6 decision: "
            + "the chevron becomes a genuine duplicate and hiding it with "
            + "AutomationProperties.AccessibilityView=\"Raw\" becomes the better fix, because a "
            + "reader would otherwise announce two ways to do one thing. Re-decide rather than "
            + "deleting this assertion.");

        MessageAssert.NotNull(chevronPeer.GetProvider<IToggleProvider>(), "the chevron no longer exposes a Toggle pattern, so nothing in the tree offers "
            + "expand/collapse to assistive technology and naming it is no longer sufficient");
    }, CancellationToken.None);

    /// <summary>
    /// A shown <see cref="Window"/> hosting one expandable <see cref="TreeViewItem"/>, with its
    /// chevron located. Every step asserts its own premise: a renamed or re-typed template part
    /// must fail loudly here rather than hand the tests above an empty set to pass over.
    /// </summary>
    private sealed class TreeUnderTest : IDisposable
    {
        private readonly Window _window;

        internal TreeUnderTest()
        {
            Item = new TreeViewItem { Header = "parent", IsExpanded = false };
            Item.Items.Add(new TreeViewItem { Header = "child" });

            TreeView tree = new();
            tree.Items.Add(Item);

            _window = new Window { Width = 400, Height = 300, Content = tree };
            _window.Show();

            // A premise assertion throws before the caller's `using` binds, so the window would
            // stay open on the shared headless session and follow the failure into every later
            // test in this assembly. Close it here instead.
            try
            {
                List<Control> parts = [.. tree.GetVisualDescendants()
                    .OfType<Control>()
                    .Where(c => c.Name == ChevronPart)];

                MessageAssert.Equal(1, parts.Count, $"expected exactly one {ChevronPart} under a templated TreeViewItem with "
                    + $"children, found {parts.Count}. Either the theme bundle did not load "
                    + "(HeadlessTestApp) or the TreeViewItem template renamed its part — in which "
                    + "case EditorPartKind no longer finds it and these tests would be checking a "
                    + "control that is not the subject.");

                MessageAssert.IsAssignableFrom<ToggleButton>(parts[0], $"{ChevronPart} is a {parts[0].GetType().Name}, not a ToggleButton. "
                    + "EditorPartKind looks for a ToggleButton, so it now finds nothing and the name "
                    + "is silently absent.");

                MessageAssert.Same(Item, parts[0].TemplatedParent, $"{ChevronPart}'s TemplatedParent is "
                    + $"{parts[0].TemplatedParent?.GetType().Name ?? "null"}, not the TreeViewItem. "
                    + "EditorParts looks in the TEMPLATING control's own template, which UIA never "
                    + "reports — it shows nesting only — so EditorPartKind has to list the part under "
                    + "another control with this.");

                Chevron = (ToggleButton)parts[0];
            }
            catch
            {
                _window.Close();
                throw;
            }
        }

        internal TreeViewItem Item { get; }

        internal ToggleButton Chevron { get; }

        public void Dispose() => _window.Close();
    }
}
