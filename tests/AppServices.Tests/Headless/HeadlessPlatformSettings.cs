using Avalonia;
using Avalonia.Platform;

namespace AppServices.Tests.Headless;

/// <summary>
/// The headless platform's settings, whose colours a test changes as an operating system's switch would.
/// With <see cref="HeadlessTestApp"/>'s binding of it, the one use this assembly makes of Avalonia's private
/// APIs (<c>AppServices.Tests.csproj</c>).
/// </summary>
/// <remarks>
/// <para>
/// Avalonia 12.1.3's headless platform binds a plain <see cref="DefaultPlatformSettings"/>, whose colours are
/// Light and never change (<c>AvaloniaHeadlessPlatform.cs</c>, 51; <c>DefaultPlatformSettings.cs</c>, 44 to
/// 58). <see cref="HeadlessTestApp"/> binds one of these in its place once the platform's services are set
/// up, which is before the application reads them: an application subscribes to its settings' changes in
/// <c>RegisterServices</c> (<c>Application.cs</c>, 255 and 342), and reads the platform's variant from the
/// locator at each change (<c>ThemeVariant.cs</c>, 115 to 121).
/// </para>
/// <para>
/// Each dispatch builds an application of its own, and its settings with it, so a change one test makes
/// reaches no other.
/// </para>
/// </remarks>
internal sealed class HeadlessPlatformSettings : DefaultPlatformSettings
{
    private PlatformColorValues _colors = new() { ThemeVariant = PlatformThemeVariant.Light };

    /// <summary>The settings <paramref name="application"/> reads, which must be one of these.</summary>
    public static HeadlessPlatformSettings Of(Application application) =>
        Assert.IsType<HeadlessPlatformSettings>(application.PlatformSettings);

    /// <inheritdoc />
    public override PlatformColorValues GetColorValues() => _colors;

    /// <summary>
    /// Changes the platform's theme variant to <paramref name="variant"/> and raises the change on the UI
    /// thread, as an operating system's switch does.
    /// </summary>
    public void Change(PlatformThemeVariant variant)
    {
        _colors = _colors with { ThemeVariant = variant };
        OnColorValuesChanged(_colors);
    }
}
