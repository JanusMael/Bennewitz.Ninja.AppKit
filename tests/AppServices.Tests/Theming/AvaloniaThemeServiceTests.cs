using System.Reflection;
using AppServices.Tests.Headless;
using AppServices.Tests.Logging;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using Bennewitz.Ninja.AppServices.Abstractions;
using Bennewitz.Ninja.AppServices.AvaloniaUI;
using Semi.Avalonia;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace AppServices.Tests.Theming;

/// <summary>
/// <see cref="AvaloniaThemeService"/> (<c>plans/00006</c>, decisions 1 to 3, step 2): the variant each mode
/// requests; the theme in effect, read through <see cref="IThemeService.IsDark"/> and
/// <see cref="IThemeService.Next"/>; the toggle and its line; each change raised once, and nothing raised for
/// no change; System following the platform's colours; and the theme reaching every window and popup while it
/// is open.
/// </summary>
/// <remarks>
/// <para>
/// A test changes the platform's colours through <see cref="HeadlessPlatformSettings"/>, as an operating
/// system's switch changes them. Each dispatch builds an application of its own, with settings of its own, so
/// the theme and the colours one test sets reach no other.
/// </para>
/// <para>
/// The headless platform opens a popup in its window's overlay layer unless
/// <see cref="AvaloniaHeadlessPlatformOptions.OverlayPopups"/> is false, when it opens one in a top level of its
/// own, as the desktop platforms do; a window without a theme has no overlay layer, and a popup then fails to
/// open (measured 2026-12-02). So the popup test runs each way, under Semi, and asserts which way each popup
/// opened.
/// </para>
/// </remarks>
public sealed class AvaloniaThemeServiceTests : IDisposable
{
    private readonly ILogger _originalLogger = Log.Logger;
    private readonly CollectingSink _log = new();

    public AvaloniaThemeServiceTests()
    {
        Log.Logger = new LoggerConfiguration().MinimumLevel.Verbose().WriteTo.Sink(_log).CreateLogger();
    }

    /// <summary>Each mode, on a platform of each colour, with the variant it requests and whether it is dark.</summary>
    public static TheoryData<ThemeMode, PlatformThemeVariant, string, bool> ModesOnEachPlatform => new()
    {
        { ThemeMode.System, PlatformThemeVariant.Light, "Default", false },
        { ThemeMode.System, PlatformThemeVariant.Dark, "Default", true },
        { ThemeMode.Light, PlatformThemeVariant.Light, "Light", false },
        { ThemeMode.Light, PlatformThemeVariant.Dark, "Light", false },
        { ThemeMode.Dark, PlatformThemeVariant.Light, "Dark", true },
        { ThemeMode.Dark, PlatformThemeVariant.Dark, "Dark", true },
    };

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public void Dispose()
    {
        Log.Logger = _originalLogger;
    }

    // -----------------------------------------------------------------------
    // Each mode
    // -----------------------------------------------------------------------

    /// <summary>
    /// Each mode requests its variant, System <see cref="ThemeVariant.Default"/> itself, whether the service is
    /// built with it or it is set from either other mode; and <see cref="IThemeService.IsDark"/> and
    /// <see cref="IThemeService.Next"/> read the theme then in effect.
    /// </summary>
    [Theory]
    [MemberData(nameof(ModesOnEachPlatform))]
    public Task Each_mode_built_with_or_set_requests_its_variant_and_IsDark_and_Next_read_the_theme_in_effect(
        ThemeMode mode, PlatformThemeVariant platform, string requested, bool dark) => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        HeadlessPlatformSettings.Of(application).Change(platform);

        using (AvaloniaThemeService built = new(application, mode))
        {
            AssertApplied(application, built, mode, requested, dark, "built with it");
        }

        foreach (ThemeMode from in ThemeModes.All.Where(other => other != mode))
        {
            using AvaloniaThemeService service = new(application, from);
            service.Mode = mode;
            AssertApplied(application, service, mode, requested, dark, $"set from {from}");
        }
    }, CancellationToken.None);

    /// <summary>
    /// A theme variant that inherits Dark, directly or through another, counts as dark; one that inherits Light,
    /// or nothing, does not. The application's theme is requested here as a host's own request would set it.
    /// </summary>
    [Theory]
    [InlineData("inherits Dark", true)]
    [InlineData("inherits Dark through another", true)]
    [InlineData("inherits Light", false)]
    [InlineData("inherits nothing", false)]
    public Task A_variant_that_inherits_Dark_is_dark_and_any_other_is_not(string variant, bool dark) =>
        Session.Dispatch(() =>
        {
            ThemeVariant dim = new("Dim", ThemeVariant.Dark);
            ThemeVariant requested = variant switch
            {
                "inherits Dark" => dim,
                "inherits Dark through another" => new ThemeVariant("Dimmer", dim),
                "inherits Light" => new ThemeVariant("Sepia", ThemeVariant.Light),
                _ => new ThemeVariant("Other", null),
            };
            // Built in the other theme, so the request changes the theme in effect, after which Next names that
            // theme again.
            ThemeMode other = dark ? ThemeMode.Light : ThemeMode.Dark;
            Application application = Application.Current!;
            using AvaloniaThemeService service = new(application, other);
            List<Raised> raised = Record(service);

            application.RequestedThemeVariant = requested;

            Assert.Equal(requested, application.ActualThemeVariant);
            Assert.Equal(dark, service.IsDark);
            Assert.Equal(other, service.Next);
            Assert.Equal([new Raised("IsDark", other, dark, other), new Raised("Next", other, dark, other)], raised);
        }, CancellationToken.None);

    /// <summary>
    /// An application that is null, or a mode that is none of the three, is refused, and changes nothing: the
    /// theme requested before stays requested, and nothing is raised.
    /// </summary>
    [Fact]
    public Task An_application_that_is_null_or_a_mode_that_is_none_of_the_three_is_refused_and_changes_nothing() =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;

            // A fresh application already requests Default, the variant a mode that is none of the three would
            // request, so Dark is requested first.
            application.RequestedThemeVariant = ThemeVariant.Dark;
            Assert.Throws<ArgumentNullException>("application", () => new AvaloniaThemeService(null!, ThemeMode.Light));
            Assert.Throws<ArgumentOutOfRangeException>("mode", () => new AvaloniaThemeService(application, (ThemeMode)3));
            Assert.Same(ThemeVariant.Dark, application.RequestedThemeVariant);
            Assert.Empty(application.DataTemplates);

            using AvaloniaThemeService service = new(application, ThemeMode.Light);
            List<Raised> raised = Record(service);
            Assert.Throws<ArgumentOutOfRangeException>("value", () => service.Mode = (ThemeMode)(-1));

            Assert.Equal(ThemeMode.Light, service.Mode);
            Assert.Same(ThemeVariant.Light, application.RequestedThemeVariant);
            Assert.Empty(raised);
        }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // The toggle
    // -----------------------------------------------------------------------

    /// <summary>
    /// A toggle sets <see cref="IThemeService.Mode"/> to the <see cref="IThemeService.Next"/> it read: the
    /// other theme from the one in effect, so a toggle from System leaves it.
    /// </summary>
    [Theory]
    [InlineData(ThemeMode.System, PlatformThemeVariant.Light, ThemeMode.Dark)]
    [InlineData(ThemeMode.System, PlatformThemeVariant.Dark, ThemeMode.Light)]
    [InlineData(ThemeMode.Light, PlatformThemeVariant.Light, ThemeMode.Dark)]
    [InlineData(ThemeMode.Light, PlatformThemeVariant.Dark, ThemeMode.Dark)]
    [InlineData(ThemeMode.Dark, PlatformThemeVariant.Light, ThemeMode.Light)]
    [InlineData(ThemeMode.Dark, PlatformThemeVariant.Dark, ThemeMode.Light)]
    public Task Toggle_goes_to_Next_and_so_leaves_System(ThemeMode from, PlatformThemeVariant platform, ThemeMode to) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            HeadlessPlatformSettings.Of(application).Change(platform);
            using AvaloniaThemeService service = new(application, from);
            bool wasDark = service.IsDark;
            Assert.Equal(to, service.Next);

            service.Toggle();

            Assert.Equal(to, service.Mode);
            Assert.Same(to == ThemeMode.Dark ? ThemeVariant.Dark : ThemeVariant.Light, application.RequestedThemeVariant);
            Assert.Equal(!wasDark, service.IsDark);
            Assert.Equal(to == ThemeMode.Dark ? ThemeMode.Light : ThemeMode.Dark, service.Next);
        }, CancellationToken.None);

    /// <summary>
    /// After a host requests a theme itself, which leaves <see cref="IThemeService.Mode"/> stale, a toggle still
    /// switches the theme in effect: setting a mode requests its variant again, even the mode the service holds.
    /// </summary>
    [Fact]
    public Task A_toggle_switches_the_theme_in_effect_even_after_a_host_requested_one_itself() => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        using AvaloniaThemeService service = new(application, ThemeMode.Light);
        application.RequestedThemeVariant = ThemeVariant.Dark;
        Assert.Equal(ThemeMode.Light, service.Mode);
        Assert.True(service.IsDark);
        List<Raised> raised = Record(service);

        service.Toggle();

        Assert.Equal(ThemeMode.Light, service.Mode);
        Assert.Same(ThemeVariant.Light, application.RequestedThemeVariant);
        Assert.False(service.IsDark);
        Assert.Equal(
            [new Raised("IsDark", ThemeMode.Light, false, ThemeMode.Dark), new Raised("Next", ThemeMode.Light, false, ThemeMode.Dark)],
            raised);
    }, CancellationToken.None);

    /// <summary>
    /// Each toggle writes one line in the family's form at Information, each mode by its name; setting
    /// <see cref="IThemeService.Mode"/> writes none.
    /// </summary>
    [Theory]
    [InlineData(ThemeMode.System, "System", "Dark")]
    [InlineData(ThemeMode.Light, "Light", "Dark")]
    [InlineData(ThemeMode.Dark, "Dark", "Light")]
    public Task Each_toggle_writes_one_line_in_the_family_s_form_and_setting_Mode_writes_none(
        ThemeMode start, string from, string to) => Session.Dispatch(() =>
    {
        using AvaloniaThemeService service = new(Application.Current!, start);

        service.Toggle();

        LogEvent line = Assert.Single(ThemeLines());
        LogLineForm.Is(line, LogEventLevel.Information, PackageLogLines.ThemeToggle, null);
        Assert.Equal(from, LogLineForm.ValueOf(line, "From"));
        Assert.Equal(to, LogLineForm.ValueOf(line, "To"));

        service.Mode = ThemeMode.System;
        service.Mode = start;
        Assert.Single(ThemeLines());
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // What it raises
    // -----------------------------------------------------------------------

    /// <summary>
    /// Setting a mode raises <c>Mode</c>, and <c>IsDark</c> and <c>Next</c> when the theme in effect changes
    /// with it, each read by then as its new value; setting the mode it holds raises nothing, and neither does a
    /// change of mode that leaves the theme in effect as it was.
    /// </summary>
    [Fact]
    public Task PropertyChanged_names_Mode_when_it_is_set_IsDark_and_Next_when_the_theme_in_effect_changes_and_nothing_when_no_value_changed() =>
        Session.Dispatch(() =>
        {
            using AvaloniaThemeService service = new(Application.Current!, ThemeMode.Light);
            List<Raised> raised = Record(service);

            service.Mode = ThemeMode.Light;
            Assert.Empty(raised);

            service.Mode = ThemeMode.Dark;
            Assert.Equal(
            [
                new Raised("IsDark", ThemeMode.Dark, true, ThemeMode.Light),
                new Raised("Next", ThemeMode.Dark, true, ThemeMode.Light),
                new Raised("Mode", ThemeMode.Dark, true, ThemeMode.Light),
            ], raised);
            raised.Clear();

            service.Mode = ThemeMode.Dark;
            Assert.Empty(raised);

            // The platform is Light, so System takes the theme in effect back to light.
            service.Mode = ThemeMode.System;
            Assert.Equal(
            [
                new Raised("IsDark", ThemeMode.System, false, ThemeMode.Dark),
                new Raised("Next", ThemeMode.System, false, ThemeMode.Dark),
                new Raised("Mode", ThemeMode.System, false, ThemeMode.Dark),
            ], raised);
            raised.Clear();

            service.Mode = ThemeMode.Light;
            service.Mode = ThemeMode.System;
            Assert.Equal(
            [
                new Raised("Mode", ThemeMode.Light, false, ThemeMode.Dark),
                new Raised("Mode", ThemeMode.System, false, ThemeMode.Dark),
            ], raised);
        }, CancellationToken.None);

    /// <summary>
    /// In System, a change of the platform's colours changes <see cref="IThemeService.IsDark"/> and
    /// <see cref="IThemeService.Next"/> and raises them; after a toggle, which leaves System, it changes nothing.
    /// </summary>
    [Fact]
    public Task In_System_a_change_of_the_platform_s_colours_changes_IsDark_and_Next_and_raises_them_and_after_a_toggle_nothing() =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            HeadlessPlatformSettings platform = HeadlessPlatformSettings.Of(application);
            using AvaloniaThemeService service = new(application, ThemeMode.Light);
            service.Mode = ThemeMode.System;
            Assert.Same(ThemeVariant.Default, application.RequestedThemeVariant);
            List<Raised> raised = Record(service);

            platform.Change(PlatformThemeVariant.Dark);
            Assert.True(service.IsDark);
            Assert.Equal(ThemeMode.Light, service.Next);
            platform.Change(PlatformThemeVariant.Light);
            Assert.False(service.IsDark);
            Assert.Equal(ThemeMode.Dark, service.Next);
            Assert.Equal(
            [
                new Raised("IsDark", ThemeMode.System, true, ThemeMode.Light),
                new Raised("Next", ThemeMode.System, true, ThemeMode.Light),
                new Raised("IsDark", ThemeMode.System, false, ThemeMode.Dark),
                new Raised("Next", ThemeMode.System, false, ThemeMode.Dark),
            ], raised);

            service.Toggle();
            raised.Clear();
            platform.Change(PlatformThemeVariant.Dark);
            platform.Change(PlatformThemeVariant.Light);
            platform.Change(PlatformThemeVariant.Dark);

            Assert.Equal(ThemeMode.Dark, service.Mode);
            Assert.True(service.IsDark);
            Assert.Empty(raised);
        }, CancellationToken.None);

    /// <summary>
    /// A disposed service leaves the theme it requested, raises nothing when the theme in effect changes, and
    /// refuses a mode and a toggle, requesting nothing.
    /// </summary>
    [Fact]
    public Task A_disposed_service_raises_nothing_and_refuses_a_mode_and_a_toggle() => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        HeadlessPlatformSettings platform = HeadlessPlatformSettings.Of(application);

        // Built in Dark, since System requests Default, which a fresh application already requests.
        AvaloniaThemeService dark = new(application, ThemeMode.Dark);
        dark.Dispose();
        Assert.Same(ThemeVariant.Dark, application.RequestedThemeVariant);

        AvaloniaThemeService service = new(application, ThemeMode.System);
        List<Raised> raised = Record(service);
        service.Dispose();
        platform.Change(PlatformThemeVariant.Dark);
        application.RequestedThemeVariant = ThemeVariant.Light;
        Assert.Empty(raised);

        Assert.Throws<ObjectDisposedException>(() => service.Mode = ThemeMode.Dark);
        Assert.Same(ThemeVariant.Light, application.RequestedThemeVariant);
        Assert.Throws<ObjectDisposedException>(service.Toggle);
        Assert.Same(ThemeVariant.Light, application.RequestedThemeVariant);
        Assert.Empty(raised);
        Assert.Empty(ThemeLines());
        service.Dispose();
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Where the theme reaches
    // -----------------------------------------------------------------------

    /// <summary>
    /// A window shown modal and one shown modeless take the theme in effect, not their owner's, and follow
    /// each toggle while they are open.
    /// </summary>
    [Fact]
    public Task A_window_shown_modal_and_one_shown_modeless_take_the_theme_in_effect_and_follow_a_toggle_while_open() =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            using AvaloniaThemeService service = new(application, ThemeMode.Light);
            Window owner = new() { Width = 400, Height = 300, RequestedThemeVariant = ThemeVariant.Dark };
            owner.Show();
            Window modeless = new() { Width = 200, Height = 100 };
            modeless.Show(owner);
            Window modal = new() { Width = 200, Height = 100 };
            Task shown = modal.ShowDialog(owner);
            Dispatcher.UIThread.RunJobs();
            Assert.True(modal.IsDialog);
            Assert.Equal(ThemeVariant.Dark, owner.ActualThemeVariant);

            foreach ((string state, ThemeVariant expected) in Toggled(service))
            {
                Assert.True(expected.Equals(modal.ActualThemeVariant), $"The modal window is {modal.ActualThemeVariant} {state}, not {expected}.");
                Assert.True(expected.Equals(modeless.ActualThemeVariant), $"The modeless window is {modeless.ActualThemeVariant} {state}, not {expected}.");
            }

            modal.Close();
            modeless.Close();
            owner.Close();
            Dispatcher.UIThread.RunJobs();
            Assert.True(shown.IsCompletedSuccessfully);
        }, CancellationToken.None);

    /// <summary>
    /// A tooltip, a flyout and a context menu opened from a control take the theme in effect and follow each
    /// toggle while open, opened in the window's overlay layer and in a top level of their own.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task A_tooltip_a_flyout_and_a_context_menu_opened_from_a_control_take_the_theme_in_effect_and_follow_a_toggle_while_open(
        bool overlay) => Session.Dispatch(() =>
    {
        bool platformOverlay = HeadlessTestApp.PlatformOptions.OverlayPopups;
        HeadlessTestApp.PlatformOptions.OverlayPopups = overlay;
        try
        {
            Application application = Application.Current!;
            application.Styles.Add(new SemiTheme());
            using AvaloniaThemeService service = new(application, ThemeMode.Light);
            Button target = new() { Content = "Target" };
            Window window = new() { Width = 400, Height = 300, Content = target };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            TextBlock tipText = new() { Text = "Tip" };
            ToolTip.SetTip(target, new ToolTip { Content = tipText });
            ToolTip.SetIsOpen(target, true);
            Dispatcher.UIThread.RunJobs();
            AssertOpenedAndFollows(service, tipText, overlay, "The tooltip");
            ToolTip.SetIsOpen(target, false);
            Dispatcher.UIThread.RunJobs();

            TextBlock flyoutText = new() { Text = "Flyout" };
            Flyout flyout = new() { Content = flyoutText };
            flyout.ShowAt(target);
            Dispatcher.UIThread.RunJobs();
            Assert.True(flyout.IsOpen);
            AssertOpenedAndFollows(service, flyoutText, overlay, "The flyout");
            flyout.Hide();
            Dispatcher.UIThread.RunJobs();

            TextBlock menuText = new() { Text = "Menu item" };
            ContextMenu menu = new() { Items = { new MenuItem { Header = menuText } } };
            target.ContextMenu = menu;
            menu.Open(target);
            Dispatcher.UIThread.RunJobs();
            Assert.True(menu.IsOpen);
            AssertOpenedAndFollows(service, menuText, overlay, "The context menu");
            menu.Close();
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            HeadlessTestApp.PlatformOptions.OverlayPopups = platformOverlay;
        }
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    /// <summary>What a change raised, and what the service read when it was raised.</summary>
    private sealed record Raised(string Property, ThemeMode Mode, bool IsDark, ThemeMode Next);

    /// <summary>Records each change <paramref name="service"/> raises, with what it reads as it raises it.</summary>
    private static List<Raised> Record(AvaloniaThemeService service)
    {
        List<Raised> raised = [];
        service.PropertyChanged += (sender, args) =>
        {
            Assert.Same(service, sender);
            raised.Add(new Raised(args.PropertyName!, service.Mode, service.IsDark, service.Next));
        };
        return raised;
    }

    private static void AssertApplied(
        Application application, AvaloniaThemeService service, ThemeMode mode, string requested, bool dark, string how)
    {
        ThemeVariant variant = requested switch
        {
            "Light" => ThemeVariant.Light,
            "Dark" => ThemeVariant.Dark,
            _ => ThemeVariant.Default,
        };
        Assert.Equal(mode, service.Mode);
        Assert.True(ReferenceEquals(variant, application.RequestedThemeVariant),
            $"{mode} {how} requested {application.RequestedThemeVariant}, not {requested}.");
        Assert.True((dark ? ThemeVariant.Dark : ThemeVariant.Light).Equals(application.ActualThemeVariant),
            $"{mode} {how} put {application.ActualThemeVariant} in effect.");
        Assert.Equal(dark, service.IsDark);
        Assert.Equal(dark ? ThemeMode.Light : ThemeMode.Dark, service.Next);
    }

    /// <summary>
    /// The theme each state should show, for a service built in Light: as shown, then toggled twice, each toggle
    /// made and its jobs run before its state is yielded.
    /// </summary>
    private static IEnumerable<(string State, ThemeVariant Expected)> Toggled(AvaloniaThemeService service)
    {
        Assert.Equal(ThemeMode.Light, service.Mode);
        yield return ("shown", ThemeVariant.Light);

        service.Toggle();
        Dispatcher.UIThread.RunJobs();
        yield return ("after a toggle", ThemeVariant.Dark);

        service.Toggle();
        Dispatcher.UIThread.RunJobs();
        yield return ("after a second toggle", ThemeVariant.Light);
    }

    /// <summary>
    /// Asserts that <paramref name="content"/> opened where <paramref name="overlay"/> says, in the window or in a
    /// popup root, and that it is in the theme in effect when shown and after each of two toggles.
    /// </summary>
    private static void AssertOpenedAndFollows(AvaloniaThemeService service, Control content, bool overlay, string what)
    {
        TopLevel? top = TopLevel.GetTopLevel(content);
        Assert.True(overlay ? top is Window : top is PopupRoot,
            $"{what} opened in {top?.GetType().Name ?? "nothing"}, with overlay popups {(overlay ? "on" : "off")}.");

        foreach ((string state, ThemeVariant expected) in Toggled(service))
        {
            Assert.True(expected.Equals(content.ActualThemeVariant), $"{what} is {content.ActualThemeVariant} {state}, not {expected}.");
        }
    }

    /// <summary>The lines the package wrote about the theme, apart from any Avalonia's own logger passes on.</summary>
    private List<LogEvent> ThemeLines() =>
        [.. _log.Events.Where(logEvent => logEvent.MessageTemplate.Text.StartsWith("[Theme.", StringComparison.Ordinal))];

    private sealed class CollectingSink : ILogEventSink
    {
        public List<LogEvent> Events { get; } = [];

        public void Emit(LogEvent logEvent) => Events.Add(logEvent);
    }
}
