using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests;
using Bennewitz.Ninja.XamlQuality;
using Bennewitz.Ninja.XamlQuality.Rules;

namespace ScopedEditors.Tests.Accessibility;

/// <summary>
/// Every tooltip this package's markup places above or below its control sets how far from it the tooltip opens.
/// XamlQuality's <c>BNXQ1023</c>, adopted 2026-12-31 with XamlQuality <c>2026.4.1230</c>.
/// </summary>
/// <remarks>
/// <para>
/// A tooltip that sets no <c>ToolTip.VerticalOffset</c> is moved 20 pixels down, which is meant for one at the
/// pointer. Placed above its control, or below it and turned up at the window's lower edge, that moves it over the
/// control, where it takes the press meant for what it covers.
/// </para>
/// <para>
/// ⚠ <b>The count is pinned, not a floor.</b> One on adoption: the style for the list in an auto-complete box's
/// popup, in <c>Themes/EditorControls.axaml</c>. A tooltip placed so anywhere else raises it, and a scan that stopped
/// seeing one lowers it. The rule reads markup alone: the placement and the offset <c>Themes/GivenPart.cs</c> sets in C# are
/// out of its sight.
/// </para>
/// </remarks>
public sealed class AxamlTooltipOffsetTests
{
    /// <summary>The tooltips the markup places above or below what they are for.</summary>
    private const int PlacedTooltips = 1;

    [Fact]
    public void Every_tooltip_placed_above_or_below_its_control_sets_its_offset()
    {
        XamlRuleResult result = new TooltipOffsetRule().Analyze(PackageSources.Markup());

        Assert.True(
            result.Skipped.Count == 0,
            $"BNXQ1023 could not decide {result.Skipped.Count} tooltip(s):\n  " + string.Join("\n  ", result.Skipped));

        Assert.True(
            result.Inspected == PlacedTooltips,
            $"BNXQ1023 inspected {result.Inspected} placed tooltip(s) under {PackageSources.Project}, where "
            + $"{PlacedTooltips} are expected. More means one was added: set its offset and raise the count. Fewer "
            + "means the scan stopped seeing one, so a clean result would cover less than it claims.");

        Assert.True(
            result.Findings.Count == 0,
            $"{result.Findings.Count} of {result.Inspected} placed tooltip(s) under {PackageSources.Project} set no "
            + "offset, so the default moves each over its control:\n  " + string.Join("\n  ", result.Findings)
            + "\n\nSet ToolTip.VerticalOffset=\"0\" where the placement is set.");
    }
}
