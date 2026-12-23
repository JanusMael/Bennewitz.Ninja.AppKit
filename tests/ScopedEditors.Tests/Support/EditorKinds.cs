namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests;

/// <summary>An editor of each kind a property's row shows, for the tests that take every kind.</summary>
internal static class EditorKinds
{
    /// <summary>
    /// Every kind, an enumeration in both of its own: one that takes its own values alone, whose row shows a combo box, and
    /// one that takes others too, whose row shows an auto-complete box.
    /// </summary>
    internal static readonly string[] All = ["Boolean", "String", "Path", "StrictEnum", "FreeFormEnum", "Number", "List", "Object"];

    /// <summary>The words <see cref="WithEverything"/> gives an editor, its path and its kind aside.</summary>
    internal static readonly string[] Given = ["fast", "safe", "The quick one", "one", "inside", "1", "inherited", "MANAGED"];

    /// <summary>
    /// An editor of <paramref name="kind"/> for the property at <paramref name="path"/>: an enumeration's values are
    /// <c>fast</c> and <c>safe</c>, a list holds one item, <c>one</c>, and an object one string, at the path and
    /// <c>.inside</c>. Where it is <paramref name="badged"/>, the property is a new one that nothing documents, and an
    /// enumeration says what its first value is.
    /// </summary>
    internal static PropertyEditorViewModel Editor(string kind, string path, string? description = null, bool locked = false, bool badged = false)
    {
        FakeEditorSchema schema = new(path, ValueTypeOf(kind))
        {
            Description = description,
            IsReadOnly = locked,
            IsNew = badged,
            IsUndocumented = badged,
            EnumValues = kind is "StrictEnum" or "FreeFormEnum" ? ["fast", "safe"] : null,
            EnumValueDescriptions = badged ? new Dictionary<string, string> { ["fast"] = "The quick one" } : [],
            Examples = kind is "FreeFormEnum" ? ["fast"] : [],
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
                list.Items.Add("one");
                return list;
            case "Object":
                return new ObjectPropertyEditorViewModel(schema, FakeEditorScope.User, [Editor("String", $"{path}.inside", description, locked, badged)]);
            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "No such editor here.");
        }
    }

    /// <summary>
    /// The same editor whose row shows everything a row may: a description with a link to a variable and one to an address, a
    /// critical danger, its scope, that it overrides another, the three badges, a value inherited from a scope of its own and
    /// the button that takes its own value back. A list holds its item twice.
    /// </summary>
    internal static PropertyEditorViewModel WithEverything(string kind, string path)
    {
        PropertyEditorViewModel editor = Editor(kind, path, CommonControls.Description, locked: true, badged: true);
        (editor as StringArrayPropertyEditorViewModel)?.Items.Add("one");

        PropertyEditorViewModel[] shown = editor is ObjectPropertyEditorViewModel { Children: var children } ? [editor, .. children] : [editor];
        foreach (PropertyEditorViewModel row in shown)
        {
            row.AttachDangerClassifier(new FakeDangerClassifier(new DangerAssessment(AppSeverity.Critical, IsDangerNow: true, CommonTemplates.Why)));
            row.IsModified = true;
            row.IsOverridden = true;
            row.EffectiveScope = FakeEditorScope.User;
            row.InheritedDisplay = "inherited";
            row.InheritedFromScope = FakeEditorScope.Managed;
        }

        return editor;
    }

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
