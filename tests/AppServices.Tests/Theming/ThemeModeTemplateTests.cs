using System.Globalization;
using System.Reflection;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.AppServices.Abstractions;
using Bennewitz.Ninja.AppServices.AvaloniaUI;
using Semi.Avalonia;

namespace AppServices.Tests.Theming;

/// <summary>
/// <see cref="ThemeModeTemplate"/> (<c>plans/00006</c>, decision 5, step 3): what each mode shows wherever a
/// control presents it once <see cref="AvaloniaThemeService"/> has put the template in its application; a
/// host's own template winning where the host declares it; the style classes a host's style selects; the
/// names a control showing a mode takes; and a menu item, a switch and a list box wired to the service.
/// </summary>
/// <remarks>
/// <para>
/// Each test that shows content runs under Semi, which it adds to its own application's styles: a theme's
/// control templates decide where content is presented, and Semi is the family's theme. Each dispatch builds an
/// application of its own, so a theme, a template or a style one test adds reaches no other.
/// </para>
/// <para>
/// The words here are the package's defaults. <c>DialogStringsTests</c> holds them to a host's resolver, and to
/// one that fails.
/// </para>
/// </remarks>
public sealed class ThemeModeTemplateTests
{
    /// <summary>Each mode, with the glyph, the label and the name it shows by default.</summary>
    public static TheoryData<ThemeMode, string, string, string> Modes => new()
    {
        { ThemeMode.System, "◐", "System", "System theme" },
        { ThemeMode.Light, "☀", "Light", "Light theme" },
        { ThemeMode.Dark, "☾", "Dark", "Dark theme" },
    };

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    // -----------------------------------------------------------------------
    // What each mode shows
    // -----------------------------------------------------------------------

    /// <summary>
    /// With no template declared, once the service is built, each mode shows its glyph and then its label, in a
    /// panel named for it, as a button's content, a menu item's header and a toggle switch's off and on content.
    /// </summary>
    [Theory]
    [MemberData(nameof(Modes))]
    public Task With_nothing_declared_each_mode_shows_its_glyph_and_label_as_a_button_s_content_a_menu_item_s_header_and_a_switch_s_off_and_on_content(
        ThemeMode mode, string glyph, string label, string name) => Session.Dispatch(() =>
    {
        using AvaloniaThemeService service = new(SemiApplication(), ThemeMode.Light);
        Button button = new() { Content = mode };
        MenuItem item = new() { Header = mode };
        ToggleSwitch toggle = new() { OffContent = mode, OnContent = mode };
        Window window = Show(new Menu { Items = { item } }, button, toggle);
        string expected = Expected(glyph, label, name);

        AssertShows(expected, button.Presenter, "a button's content");
        AssertShows(expected, item.GetVisualDescendants().OfType<ContentPresenter>().Single(presenter => Equals(presenter.Content, mode)),
            "a menu item's header");
        AssertShows(expected, Part(toggle, "PART_OffContentPresenter"), "a switch's off content");

        // Semi hides a switch's on content until it is checked, and its presenter builds nothing until then.
        toggle.IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        AssertShows(expected, Part(toggle, "PART_OnContentPresenter"), "a switch's on content");
        window.Close();
    }, CancellationToken.None);

    /// <summary>With no template declared, once the service is built, a list box's items show each mode.</summary>
    [Fact]
    public Task With_nothing_declared_a_list_box_s_items_show_each_mode_s_glyph_and_label() => Session.Dispatch(() =>
    {
        using AvaloniaThemeService service = new(SemiApplication(), ThemeMode.Light);
        ListBox list = new() { ItemsSource = ThemeModes.All };
        Window window = Show(list);

        Assert.Equal(
            [Expected("◐", "System", "System theme"), Expected("☀", "Light", "Light theme"), Expected("☾", "Dark", "Dark theme")],
            Enumerable.Range(0, 3).Select(index => Shown(Assert.IsType<ListBoxItem>(list.ContainerFromIndex(index)).Presenter)));
        window.Close();
    }, CancellationToken.None);

    /// <summary>
    /// Content shown follows each change of the mode it shows: the template builds new content for each value,
    /// and recycles none.
    /// </summary>
    [Fact]
    public Task A_button_s_content_follows_each_change_of_the_mode_it_shows() => Session.Dispatch(() =>
    {
        using AvaloniaThemeService service = new(SemiApplication(), ThemeMode.Light);
        Button button = new() { Content = ThemeMode.Light };
        Window window = Show(button);

        foreach ((ThemeMode mode, string expected) in new[]
                 {
                     (ThemeMode.Dark, Expected("☾", "Dark", "Dark theme")),
                     (ThemeMode.System, Expected("◐", "System", "System theme")),
                     (ThemeMode.Light, Expected("☀", "Light", "Light theme")),
                 })
        {
            button.Content = mode;
            Dispatcher.UIThread.RunJobs();
            AssertShows(expected, button.Presenter, $"a button whose content changed to {mode}");
        }

        window.Close();
    }, CancellationToken.None);

    /// <summary>
    /// The template matches the three modes alone, and builds nothing for any other value, a mode that is none
    /// of the three or anything that is no mode; <see cref="ThemeModeTemplate.Names"/> gives a mode that is none
    /// of the three its own text.
    /// </summary>
    [Fact]
    public void The_template_matches_the_three_modes_alone_and_a_mode_that_is_none_of_them_is_named_by_its_own_text()
    {
        ThemeModeTemplate template = new();

        Assert.All(ThemeModes.All, mode => Assert.True(template.Match(mode), $"{mode} is not matched."));
        Assert.False(template.Match((ThemeMode)7));
        Assert.False(template.Match(null));
        Assert.False(template.Match("Dark"));
        Assert.False(template.Match(2));
        Assert.Null(template.Build((ThemeMode)7));
        Assert.Null(template.Build("Dark"));
        Assert.Equal("7", ThemeModeTemplate.Names.Convert((ThemeMode)7, typeof(string), null, CultureInfo.InvariantCulture));
    }

    // -----------------------------------------------------------------------
    // A host's own template
    // -----------------------------------------------------------------------

    /// <summary>
    /// A template for a mode that the host declared on the application before the service was built is the one
    /// shown, and the service adds none of its own.
    /// </summary>
    [Fact]
    public Task A_template_the_host_declared_on_the_application_before_the_service_wins_and_the_service_adds_none() =>
        Session.Dispatch(() =>
        {
            Application application = SemiApplication();
            FuncDataTemplate<ThemeMode> host = new((mode, _) => new TextBlock { Text = $"host's {mode}" });
            application.DataTemplates.Add(host);
            using AvaloniaThemeService service = new(application, ThemeMode.Light);
            Button button = new() { Content = ThemeMode.Dark };
            Window window = Show(button);

            Assert.Same(host, Assert.Single(application.DataTemplates));
            Assert.Equal("host's Dark", Assert.IsType<TextBlock>(button.Presenter?.Child).Text);
            window.Close();
        }, CancellationToken.None);

    /// <summary>
    /// A template for a mode that the host declares on a window is the one shown in that window, and the
    /// service's in any other.
    /// </summary>
    [Fact]
    public Task A_template_the_host_declares_on_a_window_wins_there_and_the_service_s_shows_elsewhere() =>
        Session.Dispatch(() =>
        {
            using AvaloniaThemeService service = new(SemiApplication(), ThemeMode.Light);
            Button inHostWindow = new() { Content = ThemeMode.Dark };
            Window hostWindow = new() { Width = 300, Height = 200, Content = inHostWindow };
            hostWindow.DataTemplates.Add(new FuncDataTemplate<ThemeMode>((mode, _) => new TextBlock { Text = $"window's {mode}" }));
            hostWindow.Show();
            Button elsewhere = new() { Content = ThemeMode.Dark };
            Window other = Show(elsewhere);

            Assert.Equal("window's Dark", Assert.IsType<TextBlock>(inHostWindow.Presenter?.Child).Text);
            AssertShows(Expected("☾", "Dark", "Dark theme"), elsewhere.Presenter, "a button in a window that declares no template");
            hostWindow.Close();
            other.Close();
        }, CancellationToken.None);

    /// <summary>A second service built on one application adds no second template.</summary>
    [Fact]
    public Task A_second_service_adds_no_second_template() => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        using AvaloniaThemeService first = new(application, ThemeMode.Light);
        using AvaloniaThemeService second = new(application, ThemeMode.Dark);

        Assert.IsType<ThemeModeTemplate>(Assert.Single(application.DataTemplates));
    }, CancellationToken.None);

    /// <summary>
    /// A host's template for a mode stops the service adding one wherever it sits among the application's
    /// templates, after a template for something else included.
    /// </summary>
    [Fact]
    public Task A_host_s_template_for_a_mode_after_one_for_something_else_still_stops_the_service_adding_one() =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            FuncDataTemplate<string> other = new((text, _) => new TextBlock { Text = text });
            FuncDataTemplate<ThemeMode> host = new((mode, _) => new TextBlock { Text = $"host's {mode}" });
            application.DataTemplates.Add(other);
            application.DataTemplates.Add(host);
            using AvaloniaThemeService service = new(application, ThemeMode.Light);

            IDataTemplate[] expected = [other, host];
            Assert.Equal(expected, application.DataTemplates);
        }, CancellationToken.None);

    /// <summary>
    /// A host's template that matches any one mode stops the service adding its own, so a host that replaces the
    /// template replaces it for all three.
    /// </summary>
    [Fact]
    public Task A_host_s_template_that_matches_one_mode_alone_stops_the_service_adding_one() => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        FuncDataTemplate<ThemeMode> host = new(mode => mode == ThemeMode.Dark, (mode, _) => new TextBlock { Text = $"host's {mode}" });
        application.DataTemplates.Add(host);
        using AvaloniaThemeService service = new(application, ThemeMode.Light);

        Assert.Same(host, Assert.Single(application.DataTemplates));
    }, CancellationToken.None);

    /// <summary>
    /// The service puts its template in the application it is given, and none in the current one: it never reads
    /// <see cref="Application.Current"/> (<c>plans/00006</c>, decision 2).
    /// </summary>
    [Fact]
    public Task The_service_puts_its_template_in_the_application_it_is_given_and_none_in_the_current_one() =>
        Session.Dispatch(() =>
        {
            Application given = new();
            using AvaloniaThemeService service = new(given, ThemeMode.Light);

            Assert.IsType<ThemeModeTemplate>(Assert.Single(given.DataTemplates));
            Assert.Empty(Application.Current!.DataTemplates);
        }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // What a host's style selects
    // -----------------------------------------------------------------------

    /// <summary>
    /// A host's style for <c>TextBlock.ThemeModeLabel</c> reaches the label inside a button, past Semi's button
    /// template, which paints what the button presents; and one for <c>TextBlock.ThemeModeGlyph</c> the glyph.
    /// </summary>
    [Fact]
    public Task A_host_s_styles_for_TextBlock_ThemeModeLabel_and_ThemeModeGlyph_reach_the_label_and_the_glyph_inside_a_button() =>
        Session.Dispatch(() =>
        {
            Application application = SemiApplication();
            IBrush labelBrush = Brushes.Crimson;
            IBrush glyphBrush = Brushes.Teal;
            application.Styles.Add(new Style(selector => selector.OfType<TextBlock>().Class(ThemeModeTemplate.LabelClass))
            {
                Setters = { new Setter(TextBlock.ForegroundProperty, labelBrush) },
            });
            application.Styles.Add(new Style(selector => selector.OfType<TextBlock>().Class(ThemeModeTemplate.GlyphClass))
            {
                Setters = { new Setter(TextBlock.ForegroundProperty, glyphBrush) },
            });
            using AvaloniaThemeService service = new(application, ThemeMode.Light);
            Button button = new() { Content = ThemeMode.Dark };
            Window window = Show(button);

            Panel panel = Assert.IsAssignableFrom<Panel>(button.Presenter?.Child);
            TextBlock glyph = Assert.IsType<TextBlock>(panel.Children[0]);
            TextBlock label = Assert.IsType<TextBlock>(panel.Children[1]);
            Assert.Same(labelBrush, label.Foreground);
            Assert.Same(glyphBrush, glyph.Foreground);
            Assert.NotSame(labelBrush, button.Foreground);
            window.Close();
        }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Names
    // -----------------------------------------------------------------------

    /// <summary>A button and a list box's item showing a mode are named by the mode's name, not by its label.</summary>
    [Fact]
    public Task A_button_and_a_list_box_s_item_showing_a_mode_are_named_by_its_name_not_its_label() => Session.Dispatch(() =>
    {
        using AvaloniaThemeService service = new(SemiApplication(), ThemeMode.Light);
        Button button = new() { Content = ThemeMode.Dark };
        ListBox list = new() { ItemsSource = ThemeModes.All };
        Window window = Show(button, list);

        Assert.Equal("Dark theme", PeerName(button));
        Assert.Equal(
            ["System theme", "Light theme", "Dark theme"],
            Enumerable.Range(0, 3).Select(index => PeerName(list.ContainerFromIndex(index)!)));
        window.Close();
    }, CancellationToken.None);

    /// <summary><see cref="ThemeModeTemplate.Names"/> converts each mode to its name.</summary>
    [Theory]
    [InlineData(ThemeMode.System, "System theme")]
    [InlineData(ThemeMode.Light, "Light theme")]
    [InlineData(ThemeMode.Dark, "Dark theme")]
    public void Names_converts_each_mode_to_its_name(ThemeMode mode, string name)
    {
        Assert.Equal(name, ThemeModeTemplate.Names.Convert(mode, typeof(string), null, CultureInfo.InvariantCulture));
    }

    // -----------------------------------------------------------------------
    // Wired to the service
    // -----------------------------------------------------------------------

    /// <summary>
    /// A switch and a list box wired to the service as a host's markup wires them follow each change of mode,
    /// and set it: the switch is on while the theme in effect is dark, and a tap, a drag of its knob and UI
    /// Automation's toggle each run <see cref="IThemeService.Toggle"/> through the handler of its
    /// <see cref="ToggleButton.IsCheckedChanged"/>, since a drag turns it on or off without a click and so runs no
    /// command; the list box selects the mode and sets the one selected. The switch is named through
    /// <see cref="ThemeModeTemplate.Names"/>, since a switch takes no name from what it presents.
    /// </summary>
    [Fact]
    public Task A_switch_and_a_list_box_wired_to_the_service_follow_a_change_of_mode_and_set_it() => Session.Dispatch(() =>
    {
        using AvaloniaThemeService service = new(SemiApplication(), ThemeMode.Light);
        ToggleSwitch toggle = new() { DataContext = service, OffContent = ThemeMode.Light, OnContent = ThemeMode.Dark };
        toggle.Bind(ToggleButton.IsCheckedProperty, new Binding(nameof(IThemeService.IsDark)) { Mode = BindingMode.OneWay });
        toggle.IsCheckedChanged += (_, _) =>
        {
            // docs/appservices.md's handler: the theme follows the switch once the switch no longer shows it.
            if (toggle.DataContext is IThemeService theme && toggle.IsChecked is bool on && on != theme.IsDark)
            {
                theme.Toggle();
            }
        };
        toggle.Bind(AutomationProperties.NameProperty, new Binding { Source = ThemeMode.Dark, Converter = ThemeModeTemplate.Names });
        ListBox list = new() { DataContext = service, ItemsSource = ThemeModes.All };
        list.Bind(SelectingItemsControl.SelectedItemProperty, new Binding(nameof(IThemeService.Mode)) { Mode = BindingMode.TwoWay });
        Window window = Show(toggle, list);
        Control knob = toggle.GetVisualDescendants().OfType<Control>().Single(part => part.Name == "PART_MovingKnobs");

        Assert.Equal("Dark theme", PeerName(toggle));
        AssertWired(service, toggle, list, ThemeMode.Light, isDark: false, "as built");

        service.Mode = ThemeMode.Dark;
        Dispatcher.UIThread.RunJobs();
        AssertWired(service, toggle, list, ThemeMode.Dark, isDark: true, "once the service is set to Dark");

        ControlAutomationPeer.CreatePeerForElement(toggle).GetProvider<IToggleProvider>()!.Toggle();
        Dispatcher.UIThread.RunJobs();
        AssertWired(service, toggle, list, ThemeMode.Light, isDark: false, "once UI Automation toggles the switch");

        Drag(window, knob, 40);
        AssertWired(service, toggle, list, ThemeMode.Dark, isDark: true, "once the switch's knob is dragged on");

        Drag(window, knob, -40);
        AssertWired(service, toggle, list, ThemeMode.Light, isDark: false, "once the switch's knob is dragged off");

        Tap(window, knob);
        AssertWired(service, toggle, list, ThemeMode.Dark, isDark: true, "once the switch is tapped");

        ControlAutomationPeer.CreatePeerForElement(list.ContainerFromIndex(0)!).GetProvider<ISelectionItemProvider>()!.Select();
        Dispatcher.UIThread.RunJobs();
        AssertWired(service, toggle, list, ThemeMode.System, isDark: false, "once System is selected in the list");
        window.Close();
    }, CancellationToken.None);

    /// <summary>
    /// A menu item wired to the service as a host's markup wires it shows the theme a click switches to, as
    /// <see cref="ThemeToggleButton"/> does, and a click runs <see cref="IThemeService.Toggle"/>, its header following
    /// each toggle. It is named through <see cref="ThemeModeTemplate.Names"/>, since a menu item takes a name from its
    /// header only when the header is a string.
    /// </summary>
    [Fact]
    public Task A_menu_item_wired_to_the_service_shows_the_theme_a_click_switches_to_and_a_click_toggles() => Session.Dispatch(() =>
    {
        using AvaloniaThemeService service = new(SemiApplication(), ThemeMode.Light);
        MenuItem item = new() { DataContext = service };
        item.Bind(HeaderedSelectingItemsControl.HeaderProperty, new Binding(nameof(IThemeService.Next)));
        item.Bind(MenuItem.CommandProperty, new Binding(nameof(IThemeService.Toggle)));
        item.Bind(AutomationProperties.NameProperty, new Binding(nameof(IThemeService.Next)) { Converter = ThemeModeTemplate.Names });
        Window window = Show(new Menu { Items = { item } });

        AssertMenuItem(service, item, ThemeMode.Light, Expected("☾", "Dark", "Dark theme"), "Dark theme", "as built");

        // What the menu raises for a click on an item with no submenu, and for Enter on it.
        item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        AssertMenuItem(service, item, ThemeMode.Dark, Expected("☀", "Light", "Light theme"), "Light theme", "once clicked");

        item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        AssertMenuItem(service, item, ThemeMode.Light, Expected("☾", "Dark", "Dark theme"), "Dark theme", "once clicked again");
        window.Close();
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

    private static void AssertShows(string expected, ContentPresenter? presenter, string where)
    {
        string shown = Shown(presenter);
        Assert.True(expected == shown, $"{where} shows {shown},\nnot {expected}.");
    }

    private static ContentPresenter Part(TemplatedControl control, string name)
    {
        return control.GetVisualDescendants().OfType<ContentPresenter>().Single(presenter => presenter.Name == name);
    }

    /// <summary>Presses and releases the headless mouse on the middle of <paramref name="part"/>, and runs the jobs.</summary>
    private static void Tap(Window window, Control part)
    {
        Point middle = Middle(window, part);
        window.MouseMove(middle);
        window.MouseDown(middle, MouseButton.Left);
        window.MouseUp(middle, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>
    /// Presses the headless mouse on the middle of <paramref name="part"/>, moves it <paramref name="by"/> pixels
    /// across in three steps, releases it there, and runs the jobs: a drag, as a person drags a switch's knob.
    /// </summary>
    private static void Drag(Window window, Control part, double by)
    {
        Point middle = Middle(window, part);
        Point end = new(middle.X + by, middle.Y);
        window.MouseMove(middle);
        window.MouseDown(middle, MouseButton.Left);
        window.MouseMove(new Point(middle.X + (by / 4), middle.Y));
        window.MouseMove(new Point(middle.X + (by / 2), middle.Y));
        window.MouseMove(end);
        window.MouseUp(end, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static Point Middle(Window window, Control part)
    {
        return part.TranslatePoint(new Point(part.Bounds.Width / 2, part.Bounds.Height / 2), window)
               ?? throw new InvalidOperationException($"{part.Name} is not in its window.");
    }

    private static string? PeerName(Control control)
    {
        return ControlAutomationPeer.CreatePeerForElement(control).GetName();
    }

    private static void AssertWired(
        AvaloniaThemeService service, ToggleSwitch toggle, ListBox list, ThemeMode mode, bool isDark, string when)
    {
        Assert.True(mode == service.Mode, $"The service's mode is {service.Mode} {when}, not {mode}.");
        Assert.True(isDark == service.IsDark, $"The theme in effect is {(service.IsDark ? "dark" : "light")} {when}.");
        Assert.True(isDark == toggle.IsChecked, $"The switch is {(toggle.IsChecked is true ? "on" : "off")} {when}.");
        Assert.True(Equals(mode, list.SelectedItem), $"The list selects {list.SelectedItem ?? "nothing"} {when}, not {mode}.");
    }

    private static void AssertMenuItem(
        AvaloniaThemeService service, MenuItem item, ThemeMode mode, string expected, string name, string when)
    {
        Assert.True(mode == service.Mode, $"The service's mode is {service.Mode} {when}, not {mode}.");
        ContentPresenter? header = item.GetVisualDescendants().OfType<ContentPresenter>().SingleOrDefault(presenter => presenter.Content is ThemeMode);
        AssertShows(expected, header, $"the menu item's header {when}");
        string? named = PeerName(item);
        Assert.True(name == named, $"The menu item is named '{named}' {when}, not '{name}'.");
    }
}
