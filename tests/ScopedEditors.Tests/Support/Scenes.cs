using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Behaviors;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests;

/// <summary>A view the walks read: what it shows, and what of it the package answers for.</summary>
/// <param name="Shown">The controls it shows, one below the other.</param>
/// <param name="Ids">The automation id of each interactive control of the package's own in it, in no particular order.</param>
/// <param name="Parts">How many interactive parts of a theme's the package answers for in it.</param>
internal sealed record Scene(Control[] Shown, string[] Ids, int Parts)
{
    /// <summary>The controls in it that are the host's own.</summary>
    internal Control[] Hosts { get; init; } = [];

    /// <summary>Whether the host's controls are in a property's row, where the package answers for their parts too.</summary>
    internal bool IsARow { get; init; }

    /// <summary>The control that has the focus as it is read.</summary>
    internal Control? Focused { get; init; }

    /// <summary>The words it is given, which are not the package's, and each of which it shows.</summary>
    internal string[] Given { get; init; } = [];
}

/// <summary>
/// The views the walks read (<c>plans/00010</c>, decision 14): each row of the table of controls and of the table of templates,
/// a row of each editor with everything it may show, two of each at once, one locked and one not, and a host's editor that holds
/// each standard control, in a row of the package's and in one the host marks itself.
/// </summary>
/// <remarks>⚠ Two rows of a kind tell an id a row's markup writes out from one built of its property's path: one row alone has no twin.</remarks>
internal static class Scenes
{
    internal const string EveryRow = "a row of every editor";
    internal const string HostsInARow = "a host's editor in a row";
    internal const string HostsOwnRow = "a host's own row";

    /// <summary>The names of them all.</summary>
    internal static readonly string[] All =
    [
        .. CommonControls.All.Select(entry => entry.Name),
        .. CommonTemplates.All.Select(entry => entry.Type.Name),
        .. EditorKinds.All.Select(RowOf),
        EveryRow,
        HostsInARow,
        HostsOwnRow,
    ];

    /// <summary>The name of the view that shows a row whose editor is of <paramref name="kind"/>.</summary>
    internal static string RowOf(string kind) => $"a row of {kind}";

    /// <summary>The view called <paramref name="name"/>, not shown yet, in an application under <paramref name="theme"/>.</summary>
    internal static Scene Build(string name, HostTheme theme)
    {
        if (CommonControls.All.Any(entry => entry.Name == name))
        {
            return OfAControl(CommonControls.Named(name), theme);
        }

        if (CommonTemplates.All.Any(entry => entry.Type.Name == name))
        {
            CommonTemplates.Entry entry = CommonTemplates.Named(name);
            return new Scene([.. entry.Samples.Select(sample => new ContentControl { Content = sample })], [], Parts: 0) { Given = entry.Given };
        }

        return name switch
        {
            EveryRow => OfRows([.. EditorKinds.All.Select(kind => new Row(kind)), .. EditorKinds.All.Select(kind => new Row(kind, IsLocked: false))], theme),
            HostsInARow => OfAHostsEditor(theme, HostEditors.Path, editor => HostEditors.Row(HostEditors.Path, editor)),
            HostsOwnRow => OfAHostsEditor(theme, "settings.copy", editor => HostEditors.Marked(HostEditors.Property("settings.copy"), editor)),
            var _ => OfRows([new Row(EditorKinds.All.Single(kind => RowOf(kind) == name))], theme),
        };
    }

    private static Scene OfAControl(CommonControls.Entry entry, HostTheme theme)
    {
        Control built = entry.Build();
        return new Scene([built], entry.Ids, PartsIn(entry.Name, theme))
        {
            // The grid is the host's, and so is a menu it has already, where the added item alone is the package's.
            Hosts = entry.Type != typeof(CopyValue) ? []
                : built.ContextMenu is { } menu ? [built, menu, .. menu.Items.OfType<Control>()]
                : [built],
            Given = entry.Given,
        };
    }

    /// <summary>
    /// How many parts of a theme's the package answers for in a row of the table of controls: a text's two bars and what is in
    /// them, a text box's, and the two buttons that scroll the menu the package builds, where the buttons of a menu of the
    /// host's are the host's.
    /// </summary>
    private static int PartsIn(string name, HostTheme theme) => name switch
    {
        "JsonHighlightBlock" => ThemeParts.OfAScrollingView("").Length,
        "PropertyEditorWrapper" => ThemeParts.OfATextBox("", theme).Length,
        "CopyValue" => 2,
        var _ => 0,
    };

    private static Scene OfRows(Row[] rows, HostTheme theme) =>
        new(
            [.. rows.Select(row => CommonControls.WithLinks(new PropertyEditorWrapper { DataContext = EditorKinds.WithEverything(row.Kind, row.Path, row.IsLocked) }, describes: true))],
            [.. rows.SelectMany(row => IdsOf(row.Kind, row.Path))],
            rows.Sum(row => ThemeParts.OfAnEditor(row.Kind, row.Path, "", theme).Length))
        {
            Given = [.. rows.SelectMany(row => EditorKinds.GivenTo(row.Kind, row.Path)).Distinct()],
        };

    /// <summary>A row with everything it may show, whose editor is of <paramref name="Kind"/>.</summary>
    private sealed record Row(string Kind, bool IsLocked = true)
    {
        /// <summary>The path of its property, which no other row of a view has.</summary>
        internal string Path => $"{(IsLocked ? "settings" : "unlocked")}.{Kind}";
    }

    /// <summary>The ids of the package's own interactive controls in a row of <paramref name="kind"/> that shows everything.</summary>
    private static string[] IdsOf(string kind, string path) =>
    [
        path + "#reset",
        path + "#header-action",
        $"{path}#description#env:{CommonControls.Variable}",
        $"{path}#description#link:{CommonControls.Address}",
        .. kind switch
        {
            "Path" => (string[])[path, path + "#browse"],
            "FreeFormEnum" => [path + "#free-form", path + "#suggestions"],
            "List" => [$"{path}#remove:{EditorKinds.Item}", $"{path}#remove2:{EditorKinds.Item}", path + "#new-item", path + "#add"],

            // The expander is none: what a person presses is its header, a theme's part.
            "Object" => IdsOf("String", path + ".inside"),
            var _ => [path],
        },
    ];

    /// <summary>
    /// A host's editor that holds each standard control and, for Fluent, which puts its buttons in no other, a box for a
    /// clear and one for a reveal button, the first with the focus, all with no id of their own.
    /// </summary>
    private static Scene OfAHostsEditor(HostTheme theme, string at, Func<Control, Control> row)
    {
        TextBox clears = new() { Classes = { "clearButton" }, Text = "a" };
        TextBox reveals = new() { Classes = { "revealPasswordButton" }, PasswordChar = '*', Text = "secret" };
        StackPanel editor = new();
        editor.Children.AddRange([.. StandardControls.All.Select(StandardControls.Build), clears, reveals]);

        // As the host built them: what is added to one as it is shown is a theme's, or its control's.
        Control[] hosts =
        [
            .. editor.GetLogicalDescendants().OfType<Control>(),
            .. editor.Children.OfType<CommandBar>().SelectMany(bar => bar.SecondaryCommands).OfType<Control>(),
        ];
        int ofTheBoxes = (2 * ThemeParts.OfATextBox(at, theme).Length) + (theme == HostTheme.Fluent ? 2 : 0);
        return new Scene([row(editor)], [], StandardControls.All.Sum(kind => StandardControls.PartsOf(kind, at, theme).Length) + ofTheBoxes)
        {
            Hosts = hosts, IsARow = true, Focused = clears, Given = [StandardControls.Name, StandardControls.Tip, StandardControls.ShownMonth],
        };
    }
}
