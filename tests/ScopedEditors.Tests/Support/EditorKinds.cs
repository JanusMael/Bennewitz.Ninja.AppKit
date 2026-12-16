namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests;

/// <summary>An editor of each kind a property's row shows, for the tests that take every kind.</summary>
internal static class EditorKinds
{
    /// <summary>
    /// Every kind, an enumeration in both of its own: one that takes its own values alone, whose row shows a combo box, and
    /// one that takes others too, whose row shows an auto-complete box.
    /// </summary>
    internal static readonly string[] All = ["Boolean", "String", "Path", "StrictEnum", "FreeFormEnum", "Number", "List", "Object"];

    /// <summary>
    /// An editor of <paramref name="kind"/> for the property at <paramref name="path"/>: an enumeration's values are
    /// <c>fast</c> and <c>safe</c>, a list holds one item, <c>one</c>, and an object one string, at the path and
    /// <c>.inside</c>.
    /// </summary>
    internal static PropertyEditorViewModel Editor(string kind, string path, string? description = null, bool locked = false)
    {
        FakeEditorSchema schema = new(path, ValueTypeOf(kind))
        {
            Description = description,
            IsReadOnly = locked,
            EnumValues = kind is "StrictEnum" or "FreeFormEnum" ? ["fast", "safe"] : null,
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
                return new ObjectPropertyEditorViewModel(schema, FakeEditorScope.User, [Editor("String", $"{path}.inside", description, locked)]);
            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "No such editor here.");
        }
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
