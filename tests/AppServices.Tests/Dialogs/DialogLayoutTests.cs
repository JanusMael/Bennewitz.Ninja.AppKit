using System.Reflection;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.AppServices.Abstractions.Dialogs;
using Bennewitz.Ninja.AppServices.AvaloniaUI;
using Bennewitz.Ninja.AppServices.AvaloniaUI.Dialogs;
using Semi.Avalonia;

namespace AppServices.Tests.Dialogs;

/// <summary>
/// However long its message is, a question's buttons are whole in its window, a person reads the whole message
/// with the mouse or the keyboard, and the window fits its screen (<c>plans/00012</c>, decisions 7 and 9).
/// </summary>
/// <remarks>
/// ⚠ Under Semi, not under no theme as most tests of the dialogs are: a scroll viewer shows its content, and has
/// scroll bars, only through its theme's template.
/// </remarks>
public sealed class DialogLayoutTests
{
    /// <summary>The lines of a message that fits, and of one no screen here has room for.</summary>
    private const int Few = 5, Many = 160;

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    /// <summary>The three questions, each built with a message, and what Tab reaches in each, in order.</summary>
    private static readonly Dictionary<string, (Func<string, Window> Build, string[] Stops)> Questions = new()
    {
        [nameof(ConfirmDialog)] = (
            message => new ConfirmDialog("Title", message, "Delete", "Keep", icon: null),
            ["DialogText", "DialogCancel", "DialogConfirm"]),
        [nameof(MessageConfirmDialog)] = (
            message => new MessageConfirmDialog("Title", Rich(message), DialogCategory.Destructive, "Delete", "Keep", icon: null),
            ["DialogText", "DialogCancel", "DialogConfirm"]),
        [nameof(UnsavedChangesDialog)] = (
            message => new UnsavedChangesDialog("Title", Rich(message), icon: null),
            ["DialogText", "DialogDontSave", "DialogCancel", "DialogSave"]),
    };

    /// <summary>The five dialogs the service fits to the screen, each shown through it with a message.</summary>
    private static readonly Dictionary<string, Func<AvaloniaDialogService, string, Task>> Fitted = new()
    {
        [nameof(AlertDialog)] = (service, message) => service.ShowAlertAsync("Title", message),
        [nameof(MessageAlertDialog)] = (service, message) => service.ShowAlertAsync("Title", Rich(message), DialogCategory.Error),
        [nameof(ConfirmDialog)] = (service, message) => service.ShowConfirmAsync("Title", message),
        [nameof(MessageConfirmDialog)] = (service, message) => service.ShowConfirmAsync("Title", Rich(message)),
        [nameof(UnsavedChangesDialog)] = (service, message) => service.ShowUnsavedChangesAsync("Title", Rich(message)),
    };

    /// <summary>The three dialogs whose message holds paths and links, each built with one.</summary>
    private static readonly Dictionary<string, Func<DialogMessage, Window>> WithPaths = new()
    {
        [nameof(MessageAlertDialog)] = message => new MessageAlertDialog("Title", message, DialogCategory.Information, icon: null),
        [nameof(MessageConfirmDialog)] = message => new MessageConfirmDialog("Title", message, DialogCategory.Confirmation, "Delete", "Keep", icon: null),
        [nameof(UnsavedChangesDialog)] = message => new UnsavedChangesDialog("Title", message, icon: null),
    };

    public static TheoryData<string> QuestionNames => new(Questions.Keys);

    public static TheoryData<string> WithPathsNames => new(WithPaths.Keys);

    public static TheoryData<string> FittedNames => new(Fitted.Keys);

    // -----------------------------------------------------------------------
    // The questions' layout
    // -----------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(QuestionNames))]
    public Task Its_buttons_are_whole_in_its_window_as_it_opens_and_dragged_as_small_as_it_goes(string question) => UnderSemi(() =>
    {
        foreach (int lines in new[] { Few, Many })
        {
            Window window = Shown(question, lines);
            AssertButtonsWhole(window, $"{question} with {lines} lines, as it opens");

            double opened = window.Bounds.Width;
            Drag(window, new Size(1, 1));
            AssertButtonsWhole(window, $"{question} with {lines} lines, dragged as small as it goes");
            Assert.Equal(opened, window.Bounds.Width);
            Assert.Equal(window.MinHeight, window.Bounds.Height);
            window.Close();
        }
    });

    [Theory]
    [MemberData(nameof(QuestionNames))]
    public Task A_person_can_resize_it_wider_and_up_to_the_greatest_height(string question) => UnderSemi(() =>
    {
        Window window = Shown(question, Many);
        Assert.True(window.CanResize);
        Assert.Equal(DialogLayout.GreatestHeight, window.Bounds.Height);

        Drag(window, new Size(900, 1200));

        Assert.Equal(new Size(900, DialogLayout.GreatestHeight), window.Bounds.Size);
        AssertButtonsWhole(window, $"{question}, dragged as large as it goes");
        window.Close();
    });

    [Theory]
    [MemberData(nameof(QuestionNames))]
    public Task Its_scroll_bar_shows_only_while_the_message_does_not_fit(string question) => UnderSemi(() =>
    {
        Window window = Shown(question, Few);
        Assert.False(BarOf(window).IsVisible, "A message that fits has a scroll bar.");

        // Nothing scrolls and nothing is left over: the window is as high as its content, the buttons 12 below the
        // message and the margin 16, as before the message scrolled.
        ScrollViewer view = ViewOf(window);
        Assert.Equal(view.Extent.Height, view.Viewport.Height);
        double bottom = Assert.NotNull(view.TranslatePoint(new Point(0, view.Bounds.Height), window)).Y;
        Assert.All(window.GetLogicalDescendants().OfType<Button>(), button =>
        {
            double top = Assert.NotNull(button.TranslatePoint(default, window)).Y;
            Assert.Equal((12, 16), (top - bottom, window.Bounds.Height - top - button.Bounds.Height));
        });

        Drag(window, new Size(window.Width, window.MinHeight));
        Assert.True(BarOf(window).IsVisible, "The window was made too small for the message, and no scroll bar came.");

        Drag(window, new Size(window.Width, 400));
        Assert.False(BarOf(window).IsVisible, "The window was made large enough again, and the scroll bar stayed.");
        window.Close();

        window = Shown(question, Many);
        Assert.True(BarOf(window).IsVisible, "A message that does not fit has no scroll bar.");
        window.Close();
    });

    [Theory]
    [MemberData(nameof(QuestionNames))]
    public Task Tab_reaches_the_message_and_then_the_buttons_and_Page_Down_scrolls_to_its_end(string question) => UnderSemi(() =>
    {
        Window window = Shown(question, Many);
        ScrollViewer view = ViewOf(window);
        List<string?> stops = [];
        foreach (string _ in Questions[question].Stops)
        {
            DialogInput.PressKey(window, PhysicalKey.Tab);
            Control focused = Assert.IsAssignableFrom<Control>(window.FocusManager?.GetFocusedElement());
            stops.Add(AutomationProperties.GetAutomationId(focused));
            if (stops.Count > 1)
            {
                continue;
            }

            Assert.Equal(0, view.Offset.Y);
            for (int page = 0; page < Many; page++)
            {
                DialogInput.PressKey(window, PhysicalKey.PageDown);
            }

            Dispatcher.UIThread.RunJobs();
            Assert.True(view.Extent.Height > view.Viewport.Height, "The message fits, so this shows nothing.");
            Assert.Equal(view.Extent.Height - view.Viewport.Height, view.Offset.Y, tolerance: 0.5);
        }

        Assert.Equal(Questions[question].Stops, stops);
        window.Close();
    });

    // -----------------------------------------------------------------------
    // The buttons in a message's line
    // -----------------------------------------------------------------------

    /// <summary>
    /// Tab reaches the text, the 📋 after each of many paths and the dialog's buttons, once each, though the focus
    /// scrolls the message as it goes.
    /// </summary>
    [Theory]
    [MemberData(nameof(WithPathsNames))]
    public Task Tab_goes_through_every_copy_button_of_a_long_message_and_on_to_the_buttons(string dialog) => UnderSemi(() =>
    {
        Window window = ShownWithPaths(dialog);
        string?[] all = [.. window.GetLogicalDescendants().OfType<Control>().Where(control => control is Button or SelectableTextBlock).Select(AutomationProperties.GetAutomationId)];
        Assert.True(all.Length > Paths, "The message has fewer copy buttons than paths.");

        List<string?> stops = [];
        for (int press = 0; press < all.Length; press++)
        {
            DialogInput.PressKey(window, PhysicalKey.Tab);
            Dispatcher.UIThread.RunJobs();
            stops.Add(window.FocusManager?.GetFocusedElement() is Control focused ? AutomationProperties.GetAutomationId(focused) : null);
        }

        Assert.True(ViewOf(window).Offset.Y > 0, "Nothing scrolled, so this shows nothing.");
        Assert.Equal(all.Order(StringComparer.Ordinal), stops.Order(StringComparer.Ordinal));
        window.Close();
    });

    /// <summary>
    /// Enter presses the 📋 that Tab scrolled into view, and not the dialog's default button, which takes Enter while
    /// nothing has the focus and would confirm or save.
    /// </summary>
    [Theory]
    [MemberData(nameof(WithPathsNames))]
    public Task Enter_on_a_copy_button_Tab_scrolled_to_copies_its_path_and_answers_nothing(string dialog) => UnderSemi(() =>
    {
        const int Below = Paths - 8;
        Window window = ShownWithPaths(dialog);
        DialogInput.ClearClipboard(window);

        // The text comes before the paths, and before it an alert's OK.
        for (int press = 0; press < Below + (dialog == nameof(MessageAlertDialog) ? 2 : 1); press++)
        {
            DialogInput.PressKey(window, PhysicalKey.Tab);
            Dispatcher.UIThread.RunJobs();
        }

        Assert.True(ViewOf(window).Offset.Y > 0, "Nothing scrolled, so this shows nothing.");
        DialogInput.PressKey(window, PhysicalKey.Enter);
        Dispatcher.UIThread.RunJobs();

        Assert.True(window.IsVisible, "Enter closed the dialog.");
        Assert.Equal(PathOf(Below), DialogInput.ClipboardText(window));
        window.Close();
    });

    /// <summary>One click copies the path of a 📋 the view cuts, though the press scrolls it into view.</summary>
    [Theory]
    [MemberData(nameof(WithPathsNames))]
    public Task One_click_on_a_copy_button_that_is_half_in_view_copies_its_path(string dialog) => UnderSemi(() =>
    {
        const int Cut = Paths - 8;
        Window window = ShownWithPaths(dialog);
        ScrollViewer view = ViewOf(window);
        Button copy = Assert.Single(window.GetLogicalDescendants().OfType<Button>(), button => AutomationProperties.GetAutomationId(button) == $"DialogCopyPath{Cut}");
        double top = Assert.NotNull(copy.TranslatePoint(default, view)).Y;
        view.Offset = new Vector(0, top + copy.Bounds.Height * 0.7 - view.Viewport.Height);
        Dispatcher.UIThread.RunJobs();
        double scrolled = view.Offset.Y;
        Assert.True(scrolled > 0, "The copy button is whole in the first view, so this shows nothing.");
        DialogInput.ClearClipboard(window);

        DialogInput.Click(window, copy);

        Assert.True(view.Offset.Y > scrolled, "The press scrolled nothing, so this shows nothing.");
        Assert.Equal(PathOf(Cut), DialogInput.ClipboardText(window));
        window.Close();
    });

    // -----------------------------------------------------------------------
    // The screen
    // -----------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(FittedNames))]
    public Task It_opens_no_higher_than_its_screen_has_room_for_nor_than_the_greatest_height(string dialog) => UnderSemi(() =>
    {
        foreach ((double room, double expected) in new[] { (500.0, 500.0), (2000.0, DialogLayout.GreatestHeight) })
        {
            Window owner = new();
            owner.Show();
            List<(Window Dialog, Window Owner)> asked = [];
            AvaloniaDialogService service = new()
            {
                FindOwner = () => owner,
                FindRoom = (shown, over) =>
                {
                    asked.Add((shown, over));
                    return room;
                },
            };

            Task closed = Fitted[dialog](service, Lines(Many));
            Dispatcher.UIThread.RunJobs();

            Window window = Assert.Single(owner.OwnedWindows);
            Assert.Equal(dialog, window.GetType().Name);
            Assert.Equal((window, owner), Assert.Single(asked));
            Assert.Equal(expected, window.Bounds.Height);
            AssertButtonsWhole(window, $"{dialog} on a screen with room for {room}");
            window.Close();
            Dispatcher.UIThread.RunJobs();
            Assert.True(closed.IsCompletedSuccessfully, $"{dialog} closed, and the service has not answered.");
            owner.Close();
        }
    });

    [Theory]
    [InlineData(2000, 120, 720)]
    [InlineData(double.PositiveInfinity, 120, 720)]
    [InlineData(641, 120, 641)]
    [InlineData(90, 120, 120)]
    public void The_greatest_height_is_the_room_up_to_720_and_never_below_the_least(double room, double least, double expected) =>
        Assert.Equal(expected, DialogLayout.HeightWithin(room, least));

    /// <summary>A screen of 1080 pixels at 150%, its taskbar 72 of them, holds 672, a title bar of 31 among them.</summary>
    [Fact]
    public void The_room_on_a_screen_is_its_working_area_less_a_pixel_in_the_window_s_own_units_less_the_frame() =>
        Assert.Equal((1007 / 1.5) - 31, DialogLayout.RoomOn(new PixelRect(0, 0, 1920, 1008), 1.5, frame: 31), tolerance: 0.001);

    /// <summary>
    /// A dialog of the height it is given is no higher than the working area once Avalonia has rounded it up to whole
    /// pixels, without which Avalonia leaves it where it is. The first two came out a pixel higher.
    /// </summary>
    [Theory]
    [InlineData(900, 1.75, 31)]
    [InlineData(800, 2.75, 31)]
    [InlineData(1008, 1.5, 31)]
    [InlineData(1392, 1, 39)]
    public void Rounded_as_Avalonia_does_it_is_no_higher_than_the_working_area(int area, double scaling, double frame)
    {
        double room = DialogLayout.RoomOn(new PixelRect(0, 0, 1920, area), scaling, frame);

        Assert.InRange(PixelSize.FromSize(new Size(480, room + frame), scaling).Height, area - 2, area);
    }

    /// <summary>
    /// With no seam the service reads the room from the platform. The headless one has a single screen, at 100%, whose
    /// windows have no frame, so which screen is read, its scaling and the frame are not held here: they were measured
    /// on Windows (<c>PROGRESS.md</c>).
    /// </summary>
    [Fact]
    public Task The_service_reads_the_room_from_the_platform_s_screen() => UnderSemi(() =>
    {
        Window owner = new();
        owner.Show();

        double height = Assert.Single(owner.Screens.All).WorkingArea.Height;
        Assert.True(height > DialogLayout.GreatestHeight);
        Assert.Equal(height - 1, new AvaloniaDialogService().FindRoom(new ConfirmDialog("Title", "Message", "Yes", "No", icon: null), owner));
        owner.Close();
    });

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    private static Task UnderSemi(Action test) => Session.Dispatch(() =>
    {
        Application.Current!.Styles.Add(new SemiTheme());
        test();
    }, CancellationToken.None);

    private static string Lines(int count) => string.Join("\n", Enumerable.Range(1, count).Select(line => $"line {line}"));

    private static DialogMessage Rich(string text) => DialogMessage.Builder().Text(text).Build();

    private static Window Shown(string question, int lines)
    {
        Window window = Questions[question].Build(Lines(lines));
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    /// <summary>How many paths the message of <see cref="ShownWithPaths"/> lists, more than any window shows at once.</summary>
    private const int Paths = 60;

    private static string PathOf(int line) => $"C:/config/file{line}.json";

    private static Window ShownWithPaths(string dialog)
    {
        DialogMessageBuilder message = DialogMessage.Builder().Text("These files change:");
        for (int line = 1; line <= Paths; line++)
        {
            message.Text("\n").Path(PathOf(line));
        }

        Window window = WithPaths[dialog](message.Build());
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    /// <summary>Sizes <paramref name="window"/> as a drag of its edges does, as near to <paramref name="size"/> as it goes.</summary>
    private static void Drag(Window window, Size size)
    {
        window.SizeToContent = SizeToContent.Manual;
        window.Width = size.Width;
        window.Height = size.Height;
        Dispatcher.UIThread.RunJobs();
    }

    private static ScrollViewer ViewOf(Window window) => Assert.Single(window.GetLogicalDescendants().OfType<ScrollViewer>());

    private static ScrollBar BarOf(Window window)
    {
        ScrollViewer view = ViewOf(window);
        return Assert.Single(view.GetVisualDescendants().OfType<ScrollBar>(), bar => bar.TemplatedParent == view && bar.Name == "PART_VerticalScrollBar");
    }

    private static void AssertButtonsWhole(Window window, string when)
    {
        Button[] buttons = [.. window.GetLogicalDescendants().OfType<Button>()];
        Assert.NotEmpty(buttons);
        foreach (Button button in buttons)
        {
            Rect? place = button.GetTransformedBounds()?.Clip;
            Point? corner = button.TranslatePoint(default, window);
            Assert.True(place is not null && corner is not null, $"{when}: a button is not shown.");
            Rect whole = new(corner.Value, button.Bounds.Size);
            Assert.True(
                button.Bounds.Height >= 20 && new Rect(window.Bounds.Size).Contains(whole) && place.Value.Contains(whole),
                $"{when}: {AutomationProperties.GetAutomationId(button)} is at {whole}, of which {place} shows, in a window of {window.Bounds.Size}.");
        }
    }
}
