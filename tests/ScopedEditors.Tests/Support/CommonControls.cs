using Avalonia.Controls;
using Avalonia.Data;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Behaviors;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests;

/// <summary>
/// The table of controls: every control and every flyout the Avalonia package declares, and the one other class of its that
/// builds a control, <see cref="CopyValue"/>, each with what builds it as a host does (<c>plans/00010</c>, decision 14).
/// </summary>
/// <remarks>
/// <para>
/// <c>WalkTests</c> reads each row in a window of its own, so a control the package gains is read the day it is added. A
/// control or a flyout class missing here fails
/// <c>CommonControlTests.Every_control_and_flyout_class_the_package_declares_is_in_the_table</c>, and a control built in a
/// class that neither this table nor <see cref="CommonTemplates"/> holds fails <c>AssemblyQualityTests</c>' sweep of controls.
/// </para>
/// <para>
/// The style classes and the ids are written out, as a host's styles and its tests write them, so a constant whose value
/// changes fails here.
/// </para>
/// <para>
/// ⚠ A word a host gives is in the marks «», but for a variable, an address and a property's path, whose form is their own: the
/// package would write none so, and a view's word that is the package's own English is told from it (<c>WalkedWordsTests</c>).
/// </para>
/// </remarks>
internal static class CommonControls
{
    /// <summary>A variable the sample description names, which a fake contract makes a link.</summary>
    internal const string Variable = "EDITOR_HOME";

    /// <summary>What a host that describes the variable says of it.</summary>
    internal const string VariableIs = "«Where the settings are kept.»";

    /// <summary>The address the sample description names.</summary>
    internal const string Address = "https://example.com/docs";

    /// <summary>A description that holds both.</summary>
    internal const string Description = $"«Set» {Variable} «first; see» {Address}";

    /// <summary>The words of <see cref="Description"/>, in the pieces its line shows.</summary>
    internal static readonly string[] OfTheDescription = ["«Set»", Variable, "«first; see»", Address];

    /// <summary>A text whose value holds a symbol, as any text a host gives may.</summary>
    private const string Json = """{ "flow": "in → out" }""";

    /// <summary>The rows.</summary>
    internal static IReadOnlyList<Entry> All { get; } =
    [
        new("JsonHighlightBlock", typeof(JsonHighlightBlock), () => new JsonHighlightBlock { Json = Json }, "JsonHighlight", ["JsonHighlight#text"], [Json]),
        new("LinkifiedTextBlock", typeof(LinkifiedTextBlock), DescriptionWithLinks, "LinkifiedText",
            [$"LinkifiedText#env:{Variable}", $"LinkifiedText#link:{Address}"], OfTheDescription),
        new("PropertyEditorWrapper", typeof(PropertyEditorWrapper),
            () => new PropertyEditorWrapper { DataContext = EditorKinds.Editor("String", "settings.hostsName") }, "PropertyEditor", ["settings.hostsName"],
            ["hostsName", "settings.hostsName"]),
        new("TipCell", typeof(TipCell), () => new TipCell { Content = "«12»", Tip = "«Twelve points»" }, "TipCell", [], ["«12»", "«Twelve points»"]),

        // No control, so it has no style class of its own: the menu it builds for a grid that has none carries one. What the grid
        // shows is the host's, and passed over.
        new("CopyValue", typeof(CopyValue), () => GridThatCopies(menu: null), StyleClass: null, ["CopyValue#copy-value"], []),
        new("CopyValue in a host's menu", typeof(CopyValue), () => GridThatCopies(new ContextMenu { Items = { new MenuItem { Header = "«Reveal»" } } }),
            StyleClass: null, ["CopyValue#copy-value"], []),
    ];

    /// <summary>The row called <paramref name="name"/>.</summary>
    internal static Entry Named(string name) => All.Single(entry => entry.Name == name);

    /// <summary>
    /// <paramref name="control"/>, in which a description's variables are links. Where it <paramref name="describes"/> them, the
    /// host says what <see cref="Variable"/> is, and a link's tooltip shows that too.
    /// </summary>
    internal static T WithLinks<T>(T control, bool describes = false)
        where T : Control
    {
        FakeEnvVarLinks links = new();
        if (describes)
        {
            links.Descriptions[Variable] = VariableIs;
        }

        LinkifiedTextBlock.SetEnvVarLinks(control, links);
        return control;
    }

    private static LinkifiedTextBlock DescriptionWithLinks() => WithLinks(new LinkifiedTextBlock { SourceText = Description });

    private static DataGrid GridThatCopies(ContextMenu? menu)
    {
        DataGrid grid = new()
        {
            Width = 400,
            Height = 100,
            AutoGenerateColumns = false,
            IsReadOnly = true,
            ItemsSource = (string[])["«Consolas»"],
            Columns = { new DataGridTextColumn { Header = "«font»", Binding = new Binding(".") } },
            ContextMenu = menu,
        };
        CopyValue.SetIsEnabled(grid, true);
        return grid;
    }

    /// <summary>A class of the package's that a person meets as a control, or that builds one, and how a walk meets it.</summary>
    /// <param name="Name">What the walks call the row.</param>
    /// <param name="Type">The class.</param>
    /// <param name="Build">Builds what is shown, as a host builds it: the control, or one the class works on.</param>
    /// <param name="StyleClass">The style class a control carries, by which a host's style selects it.</param>
    /// <param name="Ids">
    /// The automation id of each interactive control of the package's own in it, its own included and a theme's parts aside, in
    /// no particular order.
    /// </param>
    /// <param name="Given">The words it is given, as a host gives them, each of which it shows.</param>
    internal sealed record Entry(string Name, Type Type, Func<Control> Build, string? StyleClass, string[] Ids, string[] Given);
}
