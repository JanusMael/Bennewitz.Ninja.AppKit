using System.Reflection;
using System.Text.RegularExpressions;
using Avalonia.Headless;
using Avalonia.Styling;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Themes;

/// <summary>
/// The styles for what a theme gives a part of the package's own controls, <c>Themes/EditorControls.axaml</c>
/// (<c>plans/00010</c>, decision 7).
/// </summary>
public sealed partial class EditorControlsTests
{
    private const string ControlsUri = "avares://ScopedEditors.AvaloniaUI/Themes/EditorControls.axaml";

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    /// <summary>
    /// Each selects by a class of <see cref="EditorClasses"/>, which the package's own controls carry, so a host's controls
    /// keep what their theme gives them. A selector that is a list has one in each of its parts.
    /// </summary>
    [Fact]
    public Task Each_style_selects_by_a_class_the_package_s_own_controls_carry() => Session.Dispatch(() =>
    {
        HashSet<string> classes =
        [
            .. typeof(EditorClasses).GetFields(BindingFlags.Public | BindingFlags.Static)
                                    .Where(field => field.IsLiteral)
                                    .Select(field => (string)field.GetRawConstantValue()!),
        ];
        Styles styles = Assert.IsType<Styles>(Palette.Include(ControlsUri).Loaded);
        string[] selectors = [.. styles.SelectMany(style => Assert.IsType<Style>(style).Selector!.ToString().Split(','))];

        Assert.NotEmpty(selectors);
        Assert.DoesNotContain(selectors, selector => !AClass().Matches(selector).Any(match => classes.Contains(match.Groups[1].Value)));
    }, CancellationToken.None);

    /// <summary>A style class in a selector, as <c>.ObjectExpander</c> in <c>Expander.ObjectExpander</c>.</summary>
    [GeneratedRegex(@"\.(\w+)")]
    private static partial Regex AClass();
}
