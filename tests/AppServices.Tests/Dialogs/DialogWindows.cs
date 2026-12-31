using Avalonia.Controls;
using Bennewitz.Ninja.AppServices.Abstractions.Dialogs;
using Bennewitz.Ninja.AppServices.AvaloniaUI.Dialogs;

namespace AppServices.Tests.Dialogs;

/// <summary>
/// The table of windows: every window the Avalonia package builds, with the arguments that build it and
/// the automation id of every interactive control in it (<c>plans/00007</c>, decision 4).
/// </summary>
/// <remarks>
/// <para>
/// Each window that takes a <see cref="DialogMessage"/> is built with <see cref="Message"/>, which holds
/// two paths, two links and a code block, so every kind of control a message adds is in it and every role
/// it repeats is numbered. A window class the package declares that is missing here fails
/// <see cref="DialogAccessibilityTests.Every_window_class_the_package_declares_is_in_the_table"/>.
/// </para>
/// <para>
/// Every string a row passes is one of this class's, and <see cref="Given"/> lists them, so that
/// <see cref="DialogStringsTests"/> tells the caller's words in a window from the package's.
/// </para>
/// </remarks>
internal static class DialogWindows
{
    /// <summary>Every window's title.</summary>
    internal const string Title = "Title";

    /// <summary>The message of a window that takes a string for one.</summary>
    internal const string MessageText = "Message";

    /// <summary>A confirmation's confirm label, as its caller passes it.</summary>
    internal const string ConfirmLabel = "Delete";

    /// <summary>A confirmation's cancel label, as its caller passes it.</summary>
    internal const string CancelLabel = "Keep";

    /// <summary>The input dialog's prompt.</summary>
    internal const string Prompt = "Name the new profile";

    /// <summary>The input dialog's placeholder.</summary>
    internal const string Placeholder = "Profile name";

    /// <summary>The notice dialog's body.</summary>
    internal const string NoticeBody = "line 1\nline 2";

    /// <summary>The message of the exception the fatal-error dialog shows.</summary>
    internal const string Failure = "boom";

    /// <summary>The first path in <see cref="Message"/>.</summary>
    internal const string FirstPath = @"C:\data\notes.txt";

    /// <summary>The second path in <see cref="Message"/>.</summary>
    internal const string SecondPath = @"C:\data\backup.txt";

    /// <summary>The first link in <see cref="Message"/>.</summary>
    internal const string FirstLink = "https://example.com/guide";

    /// <summary>The second link in <see cref="Message"/>.</summary>
    internal const string SecondLink = "https://example.com/questions";

    /// <summary>The text of the first link in <see cref="Message"/>.</summary>
    internal const string FirstLinkText = "the guide";

    /// <summary>The text of the second link in <see cref="Message"/>.</summary>
    internal const string SecondLinkText = "the questions";

    /// <summary>The windows, each with what builds it and the ids its interactive controls carry.</summary>
    internal static IReadOnlyList<Entry> All { get; } =
    [
        new(typeof(AlertDialog),
            () => new AlertDialog(Title, MessageText, icon: null, isError: true),
            ["DialogOk", "DialogText"], View: "DialogScroll"),
        new(typeof(MessageAlertDialog),
            () => new MessageAlertDialog(Title, Message(), DialogCategory.Error, icon: null),
            ["DialogOk", "DialogText", "DialogCopyPath", "DialogCopyPath2", "DialogOpenLink", "DialogOpenLink2",
             "DialogCode", "DialogText2"], View: "DialogScroll"),
        new(typeof(ConfirmDialog),
            () => new ConfirmDialog(Title, MessageText, ConfirmLabel, CancelLabel, icon: null),
            ["DialogText", "DialogConfirm", "DialogCancel"], View: "DialogScroll"),
        new(typeof(MessageConfirmDialog),
            () => new MessageConfirmDialog(Title, Message(), DialogCategory.Destructive, ConfirmLabel, CancelLabel, icon: null),
            ["DialogConfirm", "DialogCancel", "DialogText", "DialogCopyPath", "DialogCopyPath2", "DialogOpenLink",
             "DialogOpenLink2", "DialogCode", "DialogText2"], View: "DialogScroll"),
        new(typeof(InputDialog),
            () => new InputDialog(Title, Prompt, Placeholder, icon: null),
            ["DialogInput", "DialogOk", "DialogCancel"], Box: "DialogInput"),
        new(typeof(UnsavedChangesDialog),
            () => new UnsavedChangesDialog(Title, Message(), icon: null),
            ["DialogSave", "DialogDontSave", "DialogCancel", "DialogText", "DialogCopyPath", "DialogCopyPath2",
             "DialogOpenLink", "DialogOpenLink2"], View: "DialogScroll"),
        new(typeof(FatalErrorDialog),
            () => new FatalErrorDialog(Title, MessageText, new InvalidOperationException(Failure)),
            ["DialogDetails", "DialogCopy", "DialogClose"], View: "DialogScroll", Box: "DialogDetails"),
        new(typeof(NonFatalNoticeDialog),
            () => new NonFatalNoticeDialog(Title, MessageText, NoticeBody),
            ["DialogDetails", "DialogCopy", "DialogClose"], View: "DialogScroll", Box: "DialogDetails"),
    ];

    /// <summary>The windows that show a <see cref="DialogMessage"/>, and so its 📋 and ↗ buttons.</summary>
    internal static IReadOnlyList<string> WithMessages { get; } =
        [nameof(MessageAlertDialog), nameof(MessageConfirmDialog), nameof(UnsavedChangesDialog)];

    /// <summary>
    /// Every string a row passes its window, and every text and link in <see cref="Message"/>, also as a
    /// text block shows one that follows a code block, its leading line breaks gone.
    /// </summary>
    internal static IReadOnlyList<string> Given { get; } =
    [
        .. new[] { Title, MessageText, ConfirmLabel, CancelLabel, Prompt, Placeholder, NoticeBody, Failure }
            .Concat(Message().Segments.SelectMany(segment => new[]
            {
                segment.Value, segment.Value.TrimStart('\r', '\n'), segment.Url ?? string.Empty,
            }))
            .Where(text => text.Length > 0)
            .Distinct(StringComparer.Ordinal),
    ];

    /// <summary>
    /// The automation id of each interactive part <paramref name="theme"/> writes in the row called <paramref name="row"/>,
    /// shown or hidden: none in a control, and in a window those of its scroll viewer and of its text box, which has a
    /// scroll viewer of its own and, under Semi, a clear and a reveal button (<c>plans/00012</c>, decision 2).
    /// </summary>
    internal static string[] PartsOf(string row, HostTheme theme)
    {
        if (All.SingleOrDefault(entry => entry.Type.Name == row) is not { } window)
        {
            return [];
        }

        string[] buttons = window.Box is not null && theme == HostTheme.Semi ? [$"{window.Box}#clear", $"{window.Box}#reveal"] : [];
        return [.. new[] { window.View, window.Box }.OfType<string>().SelectMany(BarsOf), .. buttons];

        static string[] BarsOf(string id) =>
        [
            $"{id}#hscroll", $"{id}#hscroll#left", $"{id}#hscroll#page-left", $"{id}#hscroll#thumb", $"{id}#hscroll#page-right", $"{id}#hscroll#right",
            $"{id}#vscroll", $"{id}#vscroll#up", $"{id}#vscroll#page-up", $"{id}#vscroll#thumb", $"{id}#vscroll#page-down", $"{id}#vscroll#down",
        ];
    }

    /// <summary>The entry for the window class named <paramref name="name"/>.</summary>
    internal static Entry Named(string name)
    {
        return All.Single(entry => entry.Type.Name == name);
    }

    /// <summary>
    /// A message holding two paths, two links and a code block, with a line of text that holds no button
    /// before the code.
    /// </summary>
    internal static DialogMessage Message()
    {
        return DialogMessage.Builder()
                            .Text("Saved ").Path(FirstPath)
                            .Text(" and ").Path(SecondPath)
                            .Text("; read ").Hyperlink(FirstLinkText, FirstLink)
                            .Text(" or ").Hyperlink(SecondLinkText, SecondLink)
                            .Text(".\nThis line holds no button.")
                            .Code("{ \"answer\": 42 }")
                            .Text("\n\nNothing else changed.")
                            .Build();
    }

    /// <summary>A window class the package declares, what builds it, and the ids of its interactive controls.</summary>
    /// <param name="Type">The window's class.</param>
    /// <param name="Build">Builds the window, unshown.</param>
    /// <param name="Ids">The automation id of each interactive control the package builds in it, in no particular order.</param>
    /// <param name="View">The id of the scroll viewer in it, or null where it has none.</param>
    /// <param name="Box">The id of the text box in it, or null where it has none.</param>
    internal sealed record Entry(Type Type, Func<Window> Build, string[] Ids, string? View = null, string? Box = null);
}
