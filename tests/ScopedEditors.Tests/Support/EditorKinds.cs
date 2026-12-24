using CommunityToolkit.Mvvm.Input;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests;

/// <summary>An editor of each kind a property's row shows, for the tests that take every kind.</summary>
internal static class EditorKinds
{
    /// <summary>
    /// Every kind, an enumeration in both of its own: one that takes its own values alone, whose row shows a combo box, and
    /// one that takes others too, whose row shows an auto-complete box.
    /// </summary>
    internal static readonly string[] All = ["Boolean", "String", "Path", "StrictEnum", "FreeFormEnum", "Number", "List", "Object"];

    /// <summary>An enumeration's two values, and a list's item.</summary>
    internal const string First = "«fast»", Second = "«safe»", Item = "«one»";

    /// <summary>What an enumeration that is badged says of its first value.</summary>
    private const string FirstIs = "«The quick one»";

    /// <summary>The value a row that shows everything inherits.</summary>
    private const string Inherited = "«inherited»";

    /// <summary>What a row that shows everything says of a value no editor matches, and the words of the action beside its name.</summary>
    private const string Notice = "«No editor takes this shape.»", Action = "«View the flow»";

    /// <summary>The scopes of a row that shows everything: the one in effect, and the one its value is inherited from.</summary>
    private static readonly FakeEditorScope InEffect = new(2, "user", "«USER»"), InheritedFrom = new(3, "managed", "«MANAGED»", isReadOnly: true);

    /// <summary>
    /// An editor of <paramref name="kind"/> for the property at <paramref name="path"/>: an enumeration's values are
    /// <see cref="First"/> and <see cref="Second"/>, a list holds one <see cref="Item"/>, and an object one string, at the path and
    /// <c>.inside</c>. Where it is <paramref name="badged"/>, the property is a new one that nothing documents, its title is a
    /// host's, and an enumeration says what its first value is.
    /// </summary>
    internal static PropertyEditorViewModel Editor(string kind, string path, string? description = null, bool locked = false, bool badged = false)
    {
        FakeEditorSchema schema = new(path, ValueTypeOf(kind))
        {
            Title = badged ? TitleOf(kind) : null,
            Description = description,
            IsReadOnly = locked,
            IsNew = badged,
            IsUndocumented = badged,
            EnumValues = kind is "StrictEnum" or "FreeFormEnum" ? [First, Second] : null,
            EnumValueDescriptions = badged ? new Dictionary<string, string> { [First] = FirstIs } : [],
            Examples = kind is "FreeFormEnum" ? [First] : [],
        };

        switch (kind)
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
                list.Items.Add(Item);
                return list;
            case "Object":
                return new ObjectPropertyEditorViewModel(schema, FakeEditorScope.User, [Editor("String", $"{path}.inside", description, locked, badged)]);
            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "No such editor here.");
        }
    }

    /// <summary>
    /// The same editor whose row shows everything a row may: a description with a link to a variable and one to an address, a
    /// critical danger, an action beside its name, its scope, that it overrides another, the four badges, that of a lock only
    /// where it is <paramref name="locked"/>, a value inherited from a scope of its own and the button that takes its own value
    /// back. A list holds its item twice.
    /// </summary>
    internal static PropertyEditorViewModel WithEverything(string kind, string path, bool locked)
    {
        PropertyEditorViewModel editor = Editor(kind, path, CommonControls.Description, locked, badged: true);
        (editor as StringArrayPropertyEditorViewModel)?.Items.Add(Item);

        PropertyEditorViewModel[] shown = editor is ObjectPropertyEditorViewModel { Children: var children } ? [editor, .. children] : [editor];
        foreach (PropertyEditorViewModel row in shown)
        {
            row.AttachDangerClassifier(new FakeDangerClassifier(new DangerAssessment(AppSeverity.Critical, IsDangerNow: true, CommonTemplates.Why)));
            row.IsModified = true;
            row.IsOverridden = true;
            row.EffectiveScope = InEffect;
            row.InheritedDisplay = Inherited;
            row.InheritedFromScope = InheritedFrom;
            row.UnsupportedShapeNotice = Notice;
            row.HeaderActionText = Action;
            row.HeaderActionCommand = new RelayCommand(static () => { });
        }

        return editor;
    }

    /// <summary>The words <see cref="WithEverything"/> gives an editor of <paramref name="kind"/> at <paramref name="path"/>, each of which its row shows.</summary>
    internal static string[] GivenTo(string kind, string path) =>
    [
        TitleOf(kind), path, .. CommonControls.OfTheDescription, CommonControls.VariableIs, CommonTemplates.Why, InEffect.DisplayName, Inherited, InheritedFrom.DisplayName,
        Notice, Action,
        .. kind switch
        {
            "StrictEnum" or "FreeFormEnum" => (string[])[First, Second, FirstIs],
            "List" => [Item],

            // Its header says how many settings it holds.
            "Object" => [.. GivenTo("String", $"{path}.inside"), "1"],
            var _ => [],
        },
    ];

    private static string TitleOf(string kind) => $"«{kind}»";

    private static EditorValueType ValueTypeOf(string kind) => kind switch
    {
        "Boolean" => EditorValueType.Boolean,
        "Path" => EditorValueType.Path,
        "StrictEnum" or "FreeFormEnum" => EditorValueType.Enum,
        "Number" => EditorValueType.Number,
        "List" => EditorValueType.StringArray,
        "Object" => EditorValueType.Object,
        var _ => EditorValueType.String,
    };
}
