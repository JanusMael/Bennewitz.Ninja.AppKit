using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using AppServices.Tests.Dialogs;
using AppServices.Tests.Headless;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using Bennewitz.Ninja.AppServices.Abstractions;
using Bennewitz.Ninja.AppServices.AvaloniaUI;
using Semi.Avalonia;

namespace AppServices.Tests.Theming;

/// <summary>
/// <see cref="ThemeToggleButton"/> (<c>plans/00006</c>, decision 6, step 4): the theme and the styles it takes as a
/// button; the theme a click switches to, shown through the first template in reach and following a change of the
/// theme in effect; a click toggling; its name, its tooltip and its automation id, and a host's winning; and
/// listening to its service only while attached, so that once nothing else holds it, it is collected.
/// </summary>
/// <remarks>
/// <para>
/// Each test runs under Semi, which it adds to its own application's styles: Semi is the family's theme, its
/// button template presents the content, and its fill is what the headless mouse finds. Each dispatch builds an
/// application of its own, so a theme, a template or a style one test adds reaches no other.
/// </para>
/// <para>
/// <see cref="HostThemeService"/> is a service of the host's own, which puts no template in the application and
/// counts who listens to it. The words are the package's defaults; <c>DialogStringsTests</c> holds them to a
/// host's resolver, and to one that fails.
/// </para>
/// </remarks>
public sealed class ThemeToggleButtonTests
{
    /// <summary>What the button shows while a click switches to Dark, as <see cref="Shown"/> describes it.</summary>
    private static readonly string ShowsDark = Expected("☾", "Dark", "Dark theme");

    /// <summary>What the button shows while a click switches to Light, as <see cref="Shown"/> describes it.</summary>
    private static readonly string ShowsLight = Expected("☀", "Light", "Light theme");

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    // -----------------------------------------------------------------------
    // A button to Avalonia's styling
    // -----------------------------------------------------------------------

    /// <summary>
    /// Under Semi it takes the theme for a button, the template a plain button takes, and a host's <c>Button</c>
    /// style; a host's <c>Button.ThemeToggle</c> style reaches it and no plain button; and a style naming its own
    /// type, <c>:is()</c> included, selects nothing, since a selector reads the style key.
    /// </summary>
    [Fact]
    public Task Under_Semi_it_takes_the_theme_for_a_button_a_host_s_Button_style_and_its_Button_ThemeToggle_style_and_a_style_naming_its_type_selects_nothing() =>
        Session.Dispatch(() =>
        {
            Application application = SemiApplication();
            IBrush border = Brushes.Crimson;
            Thickness padding = new(7);
            Thickness margin = new(13);
            application.Styles.Add(new Style(selector => selector.OfType<Button>())
            {
                Setters = { new Setter(Button.BorderBrushProperty, border) },
            });
            application.Styles.Add(new Style(selector => selector.OfType<Button>().Class(ThemeToggleButton.StyleClass))
            {
                Setters = { new Setter(Button.PaddingProperty, padding) },
            });
            application.Styles.Add(new Style(selector => selector.OfType<ThemeToggleButton>())
            {
                Setters = { new Setter(Control.TagProperty, "selected by its type") },
            });
            application.Styles.Add(new Style(selector => selector.Is<ThemeToggleButton>())
            {
                Setters = { new Setter(Button.MarginProperty, margin) },
            });
            using AvaloniaThemeService service = new(application, ThemeMode.Light);
            ThemeToggleButton toggle = new() { Service = service };
            Button plain = new() { Content = "plain" };
            Window window = Show(toggle, plain);

            Assert.NotNull(plain.Template);
            Assert.Same(plain.Template, toggle.Template);
            Assert.Same(border, toggle.BorderBrush);
            Assert.Equal(padding, toggle.Padding);
            Assert.NotEqual(padding, plain.Padding);
            Assert.Null(toggle.Tag);
            Assert.NotEqual(margin, toggle.Margin);
            window.Close();
        }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // What it shows
    // -----------------------------------------------------------------------

    /// <summary>
    /// It shows the theme a click switches to, Dark while the theme in effect is light and Light while it is dark,
    /// through the template the service put in the application; and it follows each change of the theme in effect,
    /// a change of the platform's colours in System among them.
    /// </summary>
    [Fact]
    public Task It_shows_Next_in_both_themes_and_follows_a_change_of_the_theme_in_effect() => Session.Dispatch(() =>
    {
        Application application = SemiApplication();
        HeadlessPlatformSettings platform = HeadlessPlatformSettings.Of(application);
        using AvaloniaThemeService service = new(application, ThemeMode.Light);
        ThemeToggleButton toggle = new() { Service = service };
        Window window = Show(toggle);

        AssertShows(ShowsDark, toggle, "in Light");

        service.Mode = ThemeMode.Dark;
        Dispatcher.UIThread.RunJobs();
        AssertShows(ShowsLight, toggle, "in Dark");

        service.Mode = ThemeMode.System;
        Dispatcher.UIThread.RunJobs();
        AssertShows(ShowsDark, toggle, "in System, the platform light");

        platform.Change(PlatformThemeVariant.Dark);
        Dispatcher.UIThread.RunJobs();
        AssertShows(ShowsLight, toggle, "in System, once the platform turned dark");

        platform.Change(PlatformThemeVariant.Light);
        Dispatcher.UIThread.RunJobs();
        AssertShows(ShowsDark, toggle, "in System, once the platform turned light again");
        Assert.Null(toggle.ContentTemplate);
        window.Close();
    }, CancellationToken.None);

    /// <summary>
    /// Under a service of the host's own, with no template in reach, it takes <see cref="ThemeModeTemplate"/>'s
    /// defaults as its own content template; a template declared on its window wins there, whether it is attached
    /// there first or moved there, and moved back it takes the defaults again.
    /// </summary>
    [Fact]
    public Task With_no_template_in_reach_it_shows_the_template_s_defaults_and_a_template_declared_on_its_window_wins_wherever_it_is_attached() =>
        Session.Dispatch(() =>
        {
            Application application = SemiApplication();
            HostThemeService service = new(ThemeMode.Light);
            ThemeToggleButton moved = new() { Service = service };
            Window plain = Show(moved);
            ThemeToggleButton stays = new() { Service = service };
            Window declaring = ShowWith(new FuncDataTemplate<ThemeMode>((mode, _) => new TextBlock { Text = $"window's {mode}" }), stays);

            Assert.Empty(application.DataTemplates);
            Assert.IsType<ThemeModeTemplate>(moved.ContentTemplate);
            AssertShows(ShowsDark, moved, "in a window that declares no template");
            Assert.Null(stays.ContentTemplate);
            Assert.Equal("window's Dark", HostText(stays));

            Move(moved, declaring);
            Assert.Null(moved.ContentTemplate);
            Assert.Equal("window's Dark", HostText(moved));

            Move(moved, plain);
            Assert.IsType<ThemeModeTemplate>(moved.ContentTemplate);
            AssertShows(ShowsDark, moved, "moved back to a window that declares no template");

            service.Toggle();
            Dispatcher.UIThread.RunJobs();
            AssertShows(ShowsLight, moved, "after a toggle, in a window that declares no template");
            Assert.Equal("window's Light", HostText(stays));
            plain.Close();
            declaring.Close();
        }, CancellationToken.None);

    /// <summary>
    /// A template a host declares for one mode alone shows that mode, and the template's defaults show the other:
    /// the button looks for a template each time what it shows changes.
    /// </summary>
    [Fact]
    public Task A_template_a_host_declares_for_one_mode_alone_shows_that_mode_and_the_defaults_show_the_other() =>
        Session.Dispatch(() =>
        {
            SemiApplication();
            HostThemeService service = new(ThemeMode.Light);
            ThemeToggleButton toggle = new() { Service = service };
            Window window = ShowWith(
                new FuncDataTemplate<ThemeMode>(mode => mode == ThemeMode.Dark, (mode, _) => new TextBlock { Text = $"window's {mode}" }),
                toggle);

            Assert.Equal("window's Dark", HostText(toggle));

            service.Toggle();
            Dispatcher.UIThread.RunJobs();
            AssertShows(ShowsLight, toggle, "showing Light, for which the window declares no template");

            service.Toggle();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("window's Dark", HostText(toggle));
            window.Close();
        }, CancellationToken.None);

    /// <summary>
    /// A content template the host gives the button, on the instance or through a style for
    /// <c>Button.ThemeToggle</c>, is the one it shows, and the button neither replaces it nor takes it away, whether
    /// no other template is in reach or its window declares one; given its service before it is shown, it takes no
    /// template of its own that would beat the style's.
    /// </summary>
    [Fact]
    public Task A_content_template_the_host_gives_it_on_the_instance_or_through_a_style_is_left_alone() => Session.Dispatch(() =>
    {
        Application application = SemiApplication();
        FuncDataTemplate<ThemeMode> styled = new((mode, _) => new TextBlock { Text = $"its style's {mode}" });
        application.Styles.Add(new Style(selector => selector.OfType<Button>().Class(ThemeToggleButton.StyleClass))
        {
            Setters = { new Setter(ContentControl.ContentTemplateProperty, styled) },
        });
        HostThemeService service = new(ThemeMode.Light);
        FuncDataTemplate<ThemeMode> own = new((mode, _) => new TextBlock { Text = $"its own {mode}" });
        ThemeToggleButton alone = new() { Service = service, ContentTemplate = own };
        Window plain = Show(alone);
        ThemeToggleButton beside = new() { Service = service, ContentTemplate = own };
        Window declaring = ShowWith(new FuncDataTemplate<ThemeMode>((mode, _) => new TextBlock { Text = $"window's {mode}" }), beside);
        ThemeToggleButton byStyle = new() { Service = service };
        Window styledWindow = Show(byStyle);

        foreach (string next in new[] { "Dark", "Light" })
        {
            Assert.Same(own, alone.ContentTemplate);
            Assert.Equal($"its own {next}", HostText(alone));
            Assert.Same(own, beside.ContentTemplate);
            Assert.Equal($"its own {next}", HostText(beside));
            Assert.Same(styled, byStyle.ContentTemplate);
            Assert.Equal($"its style's {next}", HostText(byStyle));
            service.Toggle();
            Dispatcher.UIThread.RunJobs();
        }

        plain.Close();
        declaring.Close();
        styledWindow.Close();
    }, CancellationToken.None);

    /// <summary>
    /// It follows a change its service raises for every property at once, under no name or an empty one, as
    /// <see cref="INotifyPropertyChanged"/> allows.
    /// </summary>
    [Fact]
    public Task It_follows_a_change_its_service_raises_for_every_property_at_once() => Session.Dispatch(() =>
    {
        SemiApplication();
        HostThemeService service = new(ThemeMode.Light);
        ThemeToggleButton toggle = new() { Service = service };
        Window window = Show(toggle);

        service.ChangeQuietly(ThemeMode.Dark);
        service.RaiseForEveryProperty(null);
        Dispatcher.UIThread.RunJobs();
        AssertShows(ShowsLight, toggle, "after a change raised under no name");

        service.ChangeQuietly(ThemeMode.Light);
        service.RaiseForEveryProperty(string.Empty);
        Dispatcher.UIThread.RunJobs();
        AssertShows(ShowsDark, toggle, "after a change raised under an empty name");
        window.Close();
    }, CancellationToken.None);

    /// <summary>
    /// Without a service it shows nothing, and a click throws nothing; given a service it shows its Next, and the
    /// service taken away, it shows nothing again and no longer listens.
    /// </summary>
    [Fact]
    public Task Without_a_service_it_shows_nothing_and_a_click_switches_nothing() => Session.Dispatch(() =>
    {
        SemiApplication();
        ThemeToggleButton toggle = new();
        Window window = Show(toggle);

        Assert.Null(toggle.Content);
        DialogInput.Press(toggle);
        Dispatcher.UIThread.RunJobs();
        Assert.Null(toggle.Content);

        HostThemeService service = new(ThemeMode.Light);
        toggle.Service = service;
        Dispatcher.UIThread.RunJobs();
        AssertShows(ShowsDark, toggle, "once given a service");

        toggle.Service = null;
        Dispatcher.UIThread.RunJobs();
        Assert.Null(toggle.Content);
        Assert.Equal(0, service.Listeners);
        window.Close();
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // A click
    // -----------------------------------------------------------------------

    /// <summary>
    /// A click runs the service's toggle, a person's with the mouse and UI Automation's invoke alike, and the button
    /// then shows the theme the next click switches to.
    /// </summary>
    [Fact]
    public Task A_click_toggles() => Session.Dispatch(() =>
    {
        using AvaloniaThemeService service = new(SemiApplication(), ThemeMode.Light);
        ThemeToggleButton toggle = new() { Service = service };
        Window window = Show(toggle);

        DialogInput.Click(window, toggle);
        Assert.Equal(ThemeMode.Dark, service.Mode);
        AssertShows(ShowsLight, toggle, "after a click in Light");

        DialogInput.Press(toggle);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(ThemeMode.Light, service.Mode);
        AssertShows(ShowsDark, toggle, "after UI Automation's invoke in Dark");
        window.Close();
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Its name, tooltip and automation id
    // -----------------------------------------------------------------------

    /// <summary>
    /// Its peer names it by the action a click takes, holding the word its label shows: before it is shown, when a
    /// plain button showing a mode is named by the mode's English name, and after, when a plain button is named by
    /// the mode's name; and its name follows each toggle.
    /// </summary>
    [Fact]
    public Task Its_name_says_the_action_and_holds_the_word_on_screen_before_it_is_shown_and_after_and_follows_each_toggle() =>
        Session.Dispatch(() =>
        {
            using AvaloniaThemeService service = new(SemiApplication(), ThemeMode.Light);
            ThemeToggleButton toggle = new() { Service = service };
            Button plain = new() { Content = ThemeMode.Dark };

            Assert.Equal("Switch to dark theme", PeerName(toggle));
            Assert.Equal("Dark", PeerName(plain));

            Window window = Show(toggle, plain);
            Assert.Equal("Dark theme", PeerName(plain));
            Assert.Equal("Switch to dark theme", PeerName(toggle));
            AssertNameHoldsItsLabel(toggle);

            service.Toggle();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Switch to light theme", PeerName(toggle));
            AssertNameHoldsItsLabel(toggle);

            service.Toggle();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Switch to dark theme", PeerName(toggle));
            AssertNameHoldsItsLabel(toggle);
            window.Close();
        }, CancellationToken.None);

    /// <summary>
    /// Its own tooltip and automation id are not blank; a name the host sets on it, or a label it names it by,
    /// wins through each toggle; and a tooltip and an automation id the host sets on it win.
    /// </summary>
    [Fact]
    public Task A_name_a_label_a_tooltip_and_an_id_the_host_sets_on_it_win_and_its_own_tooltip_and_id_are_not_blank() =>
        Session.Dispatch(() =>
        {
            using AvaloniaThemeService service = new(SemiApplication(), ThemeMode.Light);
            ThemeToggleButton own = new() { Service = service };
            ThemeToggleButton named = new() { Service = service };
            AutomationProperties.SetName(named, "Theme");
            TextBlock caption = new() { Text = "Appearance" };
            ThemeToggleButton labelled = new() { Service = service };
            AutomationProperties.SetLabeledBy(labelled, caption);
            ThemeToggleButton hosted = new() { Service = service };
            ToolTip.SetTip(hosted, "Change the colours");
            AutomationProperties.SetAutomationId(hosted, "HostThemeButton");
            Window window = Show(caption, own, named, labelled, hosted);

            Assert.Equal("Switch between light and dark theme", ToolTip.GetTip(own));
            Assert.Equal("ThemeToggle", ThemeToggleButton.AutomationId);
            Assert.Equal(ThemeToggleButton.AutomationId, Peer(own).GetAutomationId());
            Assert.False(string.IsNullOrWhiteSpace(ToolTip.GetTip(own) as string), "Its tooltip is blank.");
            Assert.False(string.IsNullOrWhiteSpace(Peer(own).GetAutomationId()), "Its automation id is blank.");

            Assert.Equal("Change the colours", ToolTip.GetTip(hosted));
            Assert.Equal("HostThemeButton", Peer(hosted).GetAutomationId());

            for (int toggles = 0; toggles < 2; toggles++)
            {
                Assert.Equal("Theme", PeerName(named));
                Assert.Equal("Appearance", PeerName(labelled));
                service.Toggle();
                Dispatcher.UIThread.RunJobs();
            }

            window.Close();
        }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Listening only while attached
    // -----------------------------------------------------------------------

    /// <summary>
    /// It listens to its service only while attached: built, it shows the service's Next, takes no template and
    /// does not listen; removed from its window, it no longer listens and follows no change, its name still saying
    /// the theme it shows; attached again, it listens and shows the service's Next as it is then; a service set
    /// while it is attached takes the place of the one it listened to; and left in a window that closed, it no
    /// longer listens, not even to a service it is given then.
    /// </summary>
    [Fact]
    public Task It_listens_to_its_service_only_while_attached_and_follows_no_change_while_detached() => Session.Dispatch(() =>
    {
        SemiApplication();
        HostThemeService service = new(ThemeMode.Light);
        ThemeToggleButton toggle = new() { Service = service };
        Assert.Equal(ThemeMode.Dark, toggle.Content);
        Assert.Null(toggle.ContentTemplate);
        Assert.Equal(0, service.Listeners);

        Window window = Show(toggle);
        Panel root = Assert.IsAssignableFrom<Panel>(window.Content);
        Assert.Equal(1, service.Listeners);

        root.Children.Remove(toggle);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(0, service.Listeners);
        service.Toggle();
        Assert.Equal(ThemeMode.Dark, toggle.Content);
        Assert.Equal("Switch to dark theme", PeerName(toggle));

        root.Children.Add(toggle);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(1, service.Listeners);
        AssertShows(ShowsLight, toggle, "attached again after the service toggled");

        HostThemeService other = new(ThemeMode.Light);
        toggle.Service = other;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(0, service.Listeners);
        Assert.Equal(1, other.Listeners);
        AssertShows(ShowsDark, toggle, "given another service, in Light");
        other.Toggle();
        Dispatcher.UIThread.RunJobs();
        AssertShows(ShowsLight, toggle, "after its new service toggled");

        window.Close();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(0, other.Listeners);
        other.Toggle();
        Assert.Equal(ThemeMode.Light, toggle.Content);

        toggle.Service = service;
        Assert.Equal(0, service.Listeners);
        Assert.Equal(0, other.Listeners);
    }, CancellationToken.None);

    /// <summary>
    /// Once nothing else holds it, it is collected, removed from its window or left in one that closed, though its
    /// service lives on: it listened only while attached. A button never attached is collected the same way, and a
    /// control the service still holds is not, so a button the service kept would be seen.
    /// </summary>
    /// <remarks>
    /// A control removed from a shown window can stay alive until the renderer's next tick, so each round of
    /// collection forces one and runs the dispatcher's jobs first (measured 2026-12-02). Each button is built in a
    /// method of its own, never inlined, so no local of this one holds it.
    /// </remarks>
    [Fact]
    public Task Once_nothing_else_holds_it_it_is_collected_removed_from_its_window_or_left_in_one_that_closed() =>
        Session.Dispatch(() =>
        {
            using AvaloniaThemeService service = new(SemiApplication(), ThemeMode.Light);
            Window open = Show();

            Assert.False(IsAlive(NeverAttached(service)), "A button never attached was not collected, so collecting here proves nothing.");
            Assert.True(IsAlive(HeldBy(service)), "A control the service holds was collected, so a button it held would be too.");
            Assert.False(IsAlive(RemovedFrom(open, service)), "A button removed from its window is still alive.");
            Assert.False(IsAlive(LeftInAClosedWindow(service)), "A button left in a window that closed is still alive.");
            open.Close();
        }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    /// <summary>The current dispatch's application, with Semi added to its styles.</summary>
    private static Application SemiApplication()
    {
        Application application = Application.Current!;
        application.Styles.Add(new SemiTheme());
        return application;
    }

    /// <summary>Shows <paramref name="controls"/> in a window of their own, and runs its jobs.</summary>
    private static Window Show(params Control[] controls)
    {
        StackPanel root = new();
        root.Children.AddRange(controls);
        Window window = new() { Width = 400, Height = 400, Content = root };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    /// <summary>Shows <paramref name="controls"/> in a window that declares <paramref name="template"/>, and runs its jobs.</summary>
    private static Window ShowWith(IDataTemplate template, params Control[] controls)
    {
        StackPanel root = new();
        root.Children.AddRange(controls);
        Window window = new() { Width = 400, Height = 400, Content = root };
        window.DataTemplates.Add(template);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    /// <summary>
    /// Moves <paramref name="control"/> from its panel into <paramref name="window"/>'s, running the jobs after each
    /// step: any control added to another window before the layout pass of the one it left, a plain text block
    /// among them, throws there that it is on the wrong layout manager (measured 2026-12-02).
    /// </summary>
    private static void Move(Control control, Window window)
    {
        Assert.IsAssignableFrom<Panel>(control.Parent).Children.Remove(control);
        Dispatcher.UIThread.RunJobs();
        Assert.IsAssignableFrom<Panel>(window.Content).Children.Add(control);
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>What a mode shows, as <see cref="Shown"/> describes it.</summary>
    private static string Expected(string glyph, string label, string name)
    {
        return $"a panel named '{name}' holding '{glyph}' .ThemeModeGlyph, '{label}' .ThemeModeLabel";
    }

    /// <summary>What <paramref name="presenter"/> shows: a panel, its name, and each text block in it with its classes.</summary>
    private static string Shown(ContentPresenter? presenter)
    {
        if (presenter?.Child is not Panel panel)
        {
            return presenter?.Child?.GetType().Name ?? "nothing";
        }

        IEnumerable<string> children = panel.Children.Select(child => child is TextBlock block
            ? $"'{block.Text}' {string.Concat(block.Classes.Where(name => !name.StartsWith(':')).Select(name => "." + name))}"
            : child.GetType().Name);
        return $"a panel named '{AutomationProperties.GetName(panel)}' holding {string.Join(", ", children)}";
    }

    private static void AssertShows(string expected, ThemeToggleButton toggle, string when)
    {
        string shown = Shown(toggle.Presenter);
        Assert.True(expected == shown, $"The button {when} shows {shown},\nnot {expected}.");
    }

    /// <summary>The text of the text block a host's template built as the button's content.</summary>
    private static string? HostText(ThemeToggleButton toggle)
    {
        return Assert.IsType<TextBlock>(toggle.Presenter?.Child).Text;
    }

    /// <summary>Asserts that the button's name holds, whatever its case, the word its label shows.</summary>
    private static void AssertNameHoldsItsLabel(ThemeToggleButton toggle)
    {
        Panel panel = Assert.IsAssignableFrom<Panel>(toggle.Presenter?.Child);
        string label = Assert.IsType<TextBlock>(panel.Children[1]).Text ?? string.Empty;
        string? name = PeerName(toggle);
        Assert.True(label.Length > 0 && name?.Contains(label, StringComparison.OrdinalIgnoreCase) == true,
            $"Its name, \"{name}\", does not hold the word its label shows, \"{label}\".");
    }

    private static AutomationPeer Peer(Control control)
    {
        return ControlAutomationPeer.CreatePeerForElement(control);
    }

    private static string? PeerName(Control control)
    {
        return Peer(control).GetName();
    }

    /// <summary>Whether <paramref name="weak"/>'s target outlives three rounds of the renderer, the jobs and collection.</summary>
    private static bool IsAlive(WeakReference weak)
    {
        for (int round = 0; round < 3; round++)
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        return weak.IsAlive;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference NeverAttached(IThemeService service)
    {
        return new WeakReference(new ThemeToggleButton { Service = service });
    }

    /// <summary>A control that only a handler on <paramref name="service"/> holds.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference HeldBy(IThemeService service)
    {
        Button held = new();
        service.PropertyChanged += (_, _) => held.Tag = null;
        return new WeakReference(held);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference RemovedFrom(Window window, IThemeService service)
    {
        ThemeToggleButton toggle = new() { Service = service };
        Panel root = Assert.IsAssignableFrom<Panel>(window.Content);
        root.Children.Add(toggle);
        Dispatcher.UIThread.RunJobs();
        Assert.True(toggle.Presenter?.Child is Panel, "The button showed nothing before it was removed.");
        root.Children.Remove(toggle);
        return new WeakReference(toggle);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference LeftInAClosedWindow(IThemeService service)
    {
        ThemeToggleButton toggle = new() { Service = service };
        Window window = Show(toggle);
        Assert.True(toggle.Presenter?.Child is Panel, "The button showed nothing before its window closed.");
        window.Close();
        Dispatcher.UIThread.RunJobs();
        return new WeakReference(toggle);
    }

    /// <summary>
    /// A theme service of the host's own, as a host that keeps its theme its own way writes one: it puts no template
    /// in the application, and counts the handlers listening to it.
    /// </summary>
    private sealed class HostThemeService : IThemeService
    {
        private ThemeMode _mode;
        private PropertyChangedEventHandler? _changed;

        public HostThemeService(ThemeMode mode)
        {
            _mode = mode;
        }

        public event PropertyChangedEventHandler? PropertyChanged
        {
            add => _changed += value;
            remove => _changed -= value;
        }

        /// <summary>How many handlers listen to the service.</summary>
        public int Listeners => _changed?.GetInvocationList().Length ?? 0;

        public ThemeMode Mode
        {
            get => _mode;
            set
            {
                _mode = value;
                Raise(nameof(Mode));
                Raise(nameof(IsDark));
                Raise(nameof(Next));
            }
        }

        public bool IsDark => _mode == ThemeMode.Dark;

        public ThemeMode Next => IsDark ? ThemeMode.Light : ThemeMode.Dark;

        public void Toggle() => Mode = Next;

        /// <summary>Changes the mode and raises nothing, as a service that raises once for every property does first.</summary>
        public void ChangeQuietly(ThemeMode mode) => _mode = mode;

        /// <summary>Raises one change for every property at once, under <paramref name="name"/>: none, or an empty one.</summary>
        public void RaiseForEveryProperty(string? name) => _changed?.Invoke(this, new PropertyChangedEventArgs(name));

        private void Raise(string property) => _changed?.Invoke(this, new PropertyChangedEventArgs(property));
    }
}
