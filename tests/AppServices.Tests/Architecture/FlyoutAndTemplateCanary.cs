using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Markup.Xaml.Templates;

namespace AppServices.Tests.Architecture;

/// <summary>
/// A flyout and a data template made where they are used, each in the ways code makes one, read from this assembly's IL by
/// <see cref="AssemblyQualityTests.BNAQ1010_the_flyout_and_template_sweep_s_rule_reports_each_one_FlyoutAndTemplateCanary_makes"/>
/// and never run.
/// </summary>
/// <remarks>
/// ⚠ One method, one use: the test takes every method here for a use the sweep has to report. The Avalonia package makes
/// neither, so these are the only uses that show the sweep still sees one.
/// </remarks>
internal static class FlyoutAndTemplateCanary
{
    internal static object MakesAFlyout() => new Flyout();

    internal static object MakesAMenuFlyout() => new MenuFlyout();

    internal static object MakesATemplate() => new FuncDataTemplate(typeof(string), (_, _) => null);

    internal static object MakesATypedTemplate() => new FuncDataTemplate<string>((_, _) => null);

    internal static object MakesTheTemplateOfMarkup() => new DataTemplate();
}
