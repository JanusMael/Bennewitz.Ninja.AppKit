using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;

namespace AppServices.Tests.Architecture;

/// <summary>
/// A use of each member the theme sweep confines, read from this assembly's IL by
/// <see cref="AssemblyQualityTests.BNAQ1010_the_theme_sweep_s_rule_reports_each_member_it_confines_where_ThemeRequestCanary_uses_it"/>
/// and never run.
/// </summary>
/// <remarks>
/// Each method requests a theme as any type but the theme service might: by setting the property, and by giving
/// <c>SetValue</c> the property's field, on the application, on a theme variant scope and on a window. A window
/// uses <c>TopLevel</c>'s own two members, since <c>Window</c> declares neither, and the compiler binds each use to
/// the type that declares the member. The Avalonia package uses one of the six, the application's property, in the
/// service, so these are the only uses of the other five that a test reads.
/// </remarks>
internal static class ThemeRequestCanary
{
    internal static void SetsTheApplicationsTheme(Application application) =>
        application.RequestedThemeVariant = ThemeVariant.Dark;

    internal static void SetsTheApplicationsThemeThroughItsField(Application application) =>
        application.SetValue(Application.RequestedThemeVariantProperty, ThemeVariant.Dark);

    internal static void SetsAScopesTheme(ThemeVariantScope scope) =>
        scope.RequestedThemeVariant = ThemeVariant.Dark;

    internal static void SetsAScopesThemeThroughItsField(ThemeVariantScope scope) =>
        scope.SetValue(ThemeVariantScope.RequestedThemeVariantProperty, ThemeVariant.Dark);

    internal static void SetsAWindowsTheme(Window window) =>
        window.RequestedThemeVariant = ThemeVariant.Dark;

    internal static void SetsAWindowsThemeThroughItsField(Window window) =>
        window.SetValue(TopLevel.RequestedThemeVariantProperty, ThemeVariant.Dark);
}
