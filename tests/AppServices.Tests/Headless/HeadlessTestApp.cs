using AppServices.Tests.Headless;
using Avalonia;
using Avalonia.Headless;
using Avalonia.Platform;

[assembly: AvaloniaTestApplication(typeof(HeadlessTestApp))]

// What the platform does with no attribute, stated since the tests rest on it: HeadlessSessionTests says what another level would share.
[assembly: AvaloniaTestIsolation(AvaloniaTestIsolationLevel.PerTest)]

namespace AppServices.Tests.Headless;

/// <summary>
/// The Avalonia application behind this assembly's headless tests: dispatcher, layout and input,
/// no rendering, no theme, and platform colours a test can change.
/// </summary>
/// <remarks>
/// <para>
/// ⓘ No theme, unlike ScopedEditors' test app. Avalonia 12.1.3 gives every <c>ContentControl</c> a
/// default template, so a dialog a test shows works without one (<c>Dialogs/DialogInput.cs</c>). A test
/// that measures under a theme adds Semi to its own application's styles, which reach no other test.
/// </para>
/// <para>
/// The platform's settings are a <see cref="HeadlessPlatformSettings"/>, bound once the platform's services
/// are set up, so a test changes the operating system's colours through it. Until a test changes them they
/// are the headless platform's own, Light.
/// </para>
/// </remarks>
public sealed class HeadlessTestApp : Application
{
    /// <summary>
    /// The headless platform's options. The platform reads <see cref="AvaloniaHeadlessPlatformOptions.OverlayPopups"/>
    /// each time a popup opens, so a test that opens popups in top levels of their own sets it false for its
    /// run and restores it before it ends.
    /// </summary>
    internal static AvaloniaHeadlessPlatformOptions PlatformOptions { get; } = new() { UseHeadlessDrawing = true };

    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<HeadlessTestApp>()
                         .UseHeadless(PlatformOptions)
                         .AfterPlatformServicesSetup(_ => AvaloniaLocator.CurrentMutable
                                                                         .Bind<IPlatformSettings>()
                                                                         .ToConstant(new HeadlessPlatformSettings()));
    }
}
