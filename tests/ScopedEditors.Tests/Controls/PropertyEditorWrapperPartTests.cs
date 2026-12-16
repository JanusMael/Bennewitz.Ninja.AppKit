using System.Reflection;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml.Templates;
using Avalonia.Metadata;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Controls;

/// <summary>
/// Each part of a property's row carries a style class no other part carries, a constant of <see cref="EditorClasses"/>,
/// by which a host's style selects it alone in the package's rows: <c>.PropertyEditor Button.ResetButton</c>
/// (<c>plans/00010</c>, decision 7).
/// </summary>
/// <remarks>
/// The classes are written out here as a host writes them in its markup, so a constant whose value changes fails a test:
/// a host's style for the old one would select nothing, without a word.
/// </remarks>
public sealed class PropertyEditorWrapperPartTests
{
    private const string Path = "settings.part";

    /// <summary>The parts of each kind of editor, in the order its row shows them, hidden ones included.</summary>
    private static readonly Dictionary<string, string[]> PartsOfEditors = new()
    {
        ["Boolean"] = ["CheckBox.BooleanInput", "ContentControl.PropertyStatus"],
        ["String"] = ["TextBox.StringInput"],
        ["Path"] = ["TextBox.PathInput", "Button.BrowseButton"],
        ["StrictEnum"] = ["ComboBox.StrictEnumInput", "AutoCompleteBox.FreeFormEnumInput", "Button.SuggestionsButton"],
        ["FreeFormEnum"] = ["ComboBox.StrictEnumInput", "AutoCompleteBox.FreeFormEnumInput", "Button.SuggestionsButton"],
        ["Number"] = ["NumericUpDown.NumberInput"],
        ["List"] = ["TextBlock.ArrayItemLabel", "Button.RemoveButton", "TextBox.NewItemInput", "Button.AddButton"],
        ["Object"] = ["Expander.ObjectExpander", .. RowOf("TextBox.StringInput")],
    };

    /// <summary>
    /// What a style of <see cref="Marking"/> marks a control with: a property of these tests, which no theme sets, where
    /// Fluent's expander sets its header's <c>Tag</c>.
    /// </summary>
    private static readonly AttachedProperty<string?> MarkProperty =
        AvaloniaProperty.RegisterAttached<PropertyEditorWrapperPartTests, Control, string?>("Mark");

    /// <summary>The assemblies that give Avalonia's XML namespace its types.</summary>
    private static readonly Assembly[] Avalonias =
        [typeof(AvaloniaObject).Assembly, typeof(Control).Assembly, typeof(Binding).Assembly, typeof(DataTemplate).Assembly];

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public static TheoryData<HostTheme> Themes => [HostTheme.Semi, HostTheme.Fluent];

    public static TheoryData<HostTheme, string> Editors
    {
        get
        {
            TheoryData<HostTheme, string> rows = [];
            foreach (HostTheme theme in (HostTheme[])[HostTheme.Semi, HostTheme.Fluent])
            {
                foreach (string editor in PartsOfEditors.Keys)
                {
                    rows.Add(theme, editor);
                }
            }

            return rows;
        }
    }

    /// <summary>
    /// In a row of each kind of editor, an object's holding the row of a setting inside it, a host's style for each part,
    /// by its type and its class inside <c>.PropertyEditor</c>, reaches that part and nothing else.
    /// </summary>
    [Theory]
    [MemberData(nameof(Editors))]
    public Task A_host_s_style_for_a_part_s_class_reaches_that_part_of_the_row_alone(HostTheme theme, string editor) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            string[] expected = RowOf(PartsOfEditors[editor]);
            application.Styles.AddRange(expected.Distinct().Select(Marking));
            PropertyEditorWrapper row = new() { DataContext = Editor(editor) };

            ShownContent.WhileShown([row], _ =>
            {
                Control[] all = [row, .. row.GetVisualDescendants().OfType<Control>()];
                Assert.Equal(expected, all.Select(control => control.GetValue(MarkProperty)).OfType<string>());
            });
        }, CancellationToken.None);

    /// <summary>
    /// The values in an enumeration's open list are reached too, in the strict editor's combo box and in the free-form
    /// editor's auto-complete box, whose list the ▾ button opens.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_host_s_style_reaches_the_values_in_each_list_of_an_enumeration_s_editor(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            application.Styles.AddRange(((string[])["TextBlock.StrictEnumOption", "TextBlock.FreeFormEnumOption"]).Select(Marking));
            PropertyEditorWrapper strict = new() { DataContext = Editor("StrictEnum") };
            PropertyEditorWrapper freeForm = new() { DataContext = Editor("FreeFormEnum") };

            ShownContent.WhileShown([strict, freeForm], _ =>
            {
                ComboBox combo = Assert.Single(strict.GetVisualDescendants().OfType<ComboBox>());
                combo.IsDropDownOpen = true;
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(["TextBlock.StrictEnumOption fast", "TextBlock.StrictEnumOption safe"], MarkedIn(combo));
                combo.IsDropDownOpen = false;

                Button open = Assert.Single(freeForm.GetVisualDescendants().OfType<Button>(), button => button.Classes.Contains("SuggestionsButton"));
                open.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Dispatcher.UIThread.RunJobs();
                AutoCompleteBox box = Assert.Single(freeForm.GetVisualDescendants().OfType<AutoCompleteBox>());
                Assert.Equal(["TextBlock.FreeFormEnumOption fast", "TextBlock.FreeFormEnumOption safe"], MarkedIn(box));
                box.IsDropDownOpen = false;
            });

            static string[] MarkedIn(Control input)
            {
                Popup list = Assert.Single(input.GetVisualDescendants().OfType<Popup>(), popup => popup.IsOpen);
                return
                [
                    .. list.Child!.GetVisualDescendants()
                           .OfType<TextBlock>()
                           .Where(text => text.GetValue(MarkProperty) is not null)
                           .Select(text => $"{text.GetValue(MarkProperty)} {text.Text}"),
                ];
            }
        }, CancellationToken.None);

    /// <summary>
    /// In the row's markup, each control but a panel, an items control and the row nested in an object's editor, which only
    /// lay parts out, carries a class of <see cref="EditorClasses"/> that no other carries; the one class more than one
    /// carries is muted text's.
    /// </summary>
    [Fact]
    public void Each_part_in_the_row_s_markup_carries_a_class_no_other_part_carries()
    {
        string path = System.IO.Path.Combine(PackageSources.RepoRoot(), "src", "ScopedEditors.AvaloniaUI", "Controls", "PropertyEditorWrapper.axaml");
        string[] known =
        [
            .. typeof(EditorClasses).GetFields(BindingFlags.Public | BindingFlags.Static)
                                    .Where(field => field.IsLiteral)
                                    .Select(field => (string)field.GetRawConstantValue()!),
        ];
        (string What, string[] Classes)[] parts =
        [
            .. XDocument.Load(path).Descendants()
                        .Where(IsPart)
                        .Select(element => (
                            element.Name.LocalName,
                            ((string?)element.Attribute("Classes") ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries))),
        ];
        Assert.NotEmpty(parts);
        Assert.Empty(parts.SelectMany(part => part.Classes).Except(known));

        string[] shared = [.. parts.SelectMany(part => part.Classes).CountBy(name => name).Where(count => count.Value > 1).Select(count => count.Key)];
        Assert.Equal(["SecondaryText"], shared);
        Assert.Empty(parts.Where(part => !part.Classes.Except(shared).Any()).Select(part => $"{part.What} of the classes [{string.Join(' ', part.Classes)}]"));
    }

    /// <summary>The parts of a row whose editor has <paramref name="parts"/>, in the order the row shows them.</summary>
    private static string[] RowOf(params string[] parts) =>
    [
        "PropertyEditorWrapper.PropertyEditor",
        "Border.RowDivider",
        "Button.ResetButton",
        "ContentControl.PropertySeverity",
        "Border.PropertyHeading",
        "TextBlock.PropertyHeadingLabel",
        "ContentControl.PropertyScope",
        "TextBlock.OverriddenLabel",
        "Border.ReadOnlyBadge",
        "TextBlock.ReadOnlyGlyph",
        "Border.UndocumentedBadge",
        "TextBlock.UndocumentedGlyph",
        "Border.NewBadge",
        "TextBlock.NewBadgeLabel",
        "ContentControl.PropertyDanger",
        "TextBlock.PropertyDescription",
        "ContentControl.PropertyInput",
        .. parts,
        "ContentControl.InheritedScope",
        "TextBlock.InheritedValue",
    ];

    /// <summary>
    /// A host's style for <paramref name="part"/>, its type and its class, inside a row, which marks what it reaches with
    /// the part's name; for the row itself, its own type and its class, since a user control is styled by its own type and
    /// not as a <c>UserControl</c>.
    /// </summary>
    private static Style Marking(string part)
    {
        string[] names = part.Split('.');
        Setter mark = new(MarkProperty, part);
        if (names[1] == "PropertyEditor")
        {
            return new Style(selector => selector.OfType<PropertyEditorWrapper>().Class("PropertyEditor")) { Setters = { mark } };
        }

        Type type = typeof(Control).Assembly.GetType($"Avalonia.Controls.{names[0]}", throwOnError: true)!;
        return new Style(selector => selector.Class("PropertyEditor").Descendant().OfType(type).Class(names[1])) { Setters = { mark } };
    }

    /// <summary>Whether <paramref name="element"/> is a control of the row that shows something of its own.</summary>
    private static bool IsPart(XElement element)
    {
        // An element that gives a property of its parent's, as <ToolTip.Tip> does.
        if (element.Name.LocalName.Contains('.'))
        {
            return false;
        }

        Type type = TypeOf(element);
        return typeof(Control).IsAssignableFrom(type)
               && !typeof(Panel).IsAssignableFrom(type)
               && !typeof(UserControl).IsAssignableFrom(type)
               && type != typeof(ItemsControl);
    }

    /// <summary>
    /// The type <paramref name="element"/> is of, found as Avalonia's XAML compiler finds it. It must have one: a control
    /// this passed over would be a part with no class that no test sees.
    /// </summary>
    private static Type TypeOf(XElement element)
    {
        const string Using = "using:";
        string space = element.Name.NamespaceName;
        string name = element.Name.LocalName;
        Type? type = space.StartsWith(Using, StringComparison.Ordinal)
            ? typeof(PropertyEditorWrapper).Assembly.GetType($"{space[Using.Length..]}.{name}")
            : Avalonias.SelectMany(assembly => assembly.GetCustomAttributes<XmlnsDefinitionAttribute>()
                                                       .Where(definition => definition.XmlNamespace == space)
                                                       .Select(definition => assembly.GetType($"{definition.ClrNamespace}.{name}")))
                       .FirstOrDefault(found => found is not null);
        return type ?? throw new InvalidOperationException($"The row's markup holds a <{name}> of {space}, and these tests know no such type.");
    }

    private static PropertyEditorViewModel Editor(string editor)
    {
        FakeEditorSchema schema = new(Path, editor switch
        {
            "Boolean" => EditorValueType.Boolean,
            "Path" => EditorValueType.Path,
            "StrictEnum" or "FreeFormEnum" => EditorValueType.Enum,
            "Number" => EditorValueType.Number,
            "List" => EditorValueType.StringArray,
            "Object" => EditorValueType.Object,
            var _ => EditorValueType.String,
        })
        {
            EnumValues = editor is "StrictEnum" or "FreeFormEnum" ? ["fast", "safe"] : null,
            Examples = editor is "FreeFormEnum" ? ["fast"] : [],
        };

        switch (editor)
        {
            case "Boolean":
                return new BooleanPropertyEditorViewModel(schema, FakeEditorScope.User);
            case "String":
                return new StringPropertyEditorViewModel(schema, FakeEditorScope.User);
            case "Path":
                return new PathPropertyEditorViewModel(schema, FakeEditorScope.User);
            case "StrictEnum" or "FreeFormEnum":
                return new EnumPropertyEditorViewModel(schema, FakeEditorScope.User);
            case "Number":
                return new NumberPropertyEditorViewModel(schema, FakeEditorScope.User);
            case "List":
                StringArrayPropertyEditorViewModel list = new(schema, FakeEditorScope.User);
                list.Items.Add("one");
                return list;
            case "Object":
                return new ObjectPropertyEditorViewModel(
                    schema, FakeEditorScope.User, [new StringPropertyEditorViewModel(new FakeEditorSchema($"{Path}.inside"), FakeEditorScope.User)]);
            default:
                throw new ArgumentOutOfRangeException(nameof(editor), editor, "No such editor here.");
        }
    }
}
