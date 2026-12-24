using Avalonia;
using Bennewitz.Ninja.ScopedEditors.Abstractions;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

/// <summary>
/// The style classes that carry the package's colours (<c>plans/00010</c>, decision 4): each part the package colours
/// carries one, a state adds the class of its value, and the palette's styles in <c>Themes/EditorColors.axaml</c> set
/// each class's property from its key of <see cref="EditorColors"/>.
/// </summary>
/// <remarks>
/// <para>
/// Each palette style selects by its class alone, so it sets its property on whatever carries the class: the classes
/// of text set the foreground, which a text block, a run and a content control take, and those of a fill or a border
/// set that property of a border. A host's style for a class, added after the include, wins over the palette's, and a
/// host colouring another property of a part sets it in a style of its own selected by the part's class.
/// </para>
/// <para>
/// A class that colours nothing only names a control or a part, so that a host's style reaches it alone. Each control
/// the package ships carries one, as <see cref="LinkifiedText"/>, since to Avalonia's styling it is the standard
/// control it derives from, and a style naming its own type selects nothing (decision 7).
/// </para>
/// <para>
/// No name here is one Semi's or Fluent's own styles select, as Semi's <c>Secondary</c> and <c>Danger</c> are.
/// </para>
/// </remarks>
public static class EditorClasses
{
    // The parts of a property's row, in the order the row shows them, each of a class no other part carries. But for the
    // line below the row, the fill and the text of its name, and the badge that marks it new, with its glyph and its word,
    // each colours nothing and only names its part.

    /// <summary>
    /// A <see cref="Controls.PropertyEditorWrapper"/>, a property's row: it colours nothing, and a host's style reaches one
    /// part of the package's rows alone by it and the part's own class, as <c>.PropertyEditor Button.ResetButton</c>.
    /// </summary>
    public const string PropertyEditor = "PropertyEditor";

    /// <summary>A row's border, whose line below the row takes <see cref="EditorColors.RowDividerBrush"/>.</summary>
    public const string RowDivider = "RowDivider";

    /// <summary>A row's button that takes the value away at the scope being edited.</summary>
    public const string ResetButton = "ResetButton";

    /// <summary>What shows a row's severity, in the template for one; its font size is the base of the glyph's.</summary>
    public const string PropertySeverity = "PropertySeverity";

    /// <summary>The fill behind a row's property name, <see cref="EditorColors.AppPropertyHeadingBackgroundBrush"/>.</summary>
    public const string PropertyHeading = "PropertyHeading";

    /// <summary>A row's property name, <see cref="EditorColors.AppPropertyHeadingBrush"/>.</summary>
    public const string PropertyHeadingLabel = "PropertyHeadingLabel";

    /// <summary>The link beside a row's name that does what the row's editor offers there, in the theme's look for one.</summary>
    public const string HeaderAction = "HeaderAction";

    /// <summary>The words of that link.</summary>
    public const string HeaderActionLabel = "HeaderActionLabel";

    /// <summary>What shows the scope a row's value comes from, in the template for one.</summary>
    public const string PropertyScope = "PropertyScope";

    /// <summary>The word that says a narrower scope overrides a row's value.</summary>
    public const string OverriddenLabel = "OverriddenLabel";

    /// <summary>What marks a row that cannot be edited, read by its word, around its glyph.</summary>
    public const string ReadOnlyBadge = "ReadOnlyBadge";

    /// <summary>The glyph, 🔒, that marks a row that cannot be edited.</summary>
    public const string ReadOnlyGlyph = "ReadOnlyGlyph";

    /// <summary>What marks a setting its product does not document, read by its word, around its glyph.</summary>
    public const string UndocumentedBadge = "UndocumentedBadge";

    /// <summary>The glyph, 🕵, that marks a setting its product does not document.</summary>
    public const string UndocumentedGlyph = "UndocumentedGlyph";

    /// <summary>The badge that marks a setting new, read by its word, and its fill, <see cref="EditorColors.AccentBackgroundBrush"/>.</summary>
    public const string NewBadge = "NewBadge";

    /// <summary>The glyph, ✨, and the word of the badge that marks a setting new, one text, <see cref="EditorColors.AccentBrush"/>.</summary>
    public const string NewBadgeLabel = "NewBadgeLabel";

    /// <summary>What marks a value no editor matches, shown as a plain text box, read by its word, around its glyph.</summary>
    public const string UnsupportedShapeBadge = "UnsupportedShapeBadge";

    /// <summary>The glyph, ⚠, that marks a value no editor matches.</summary>
    public const string UnsupportedShapeGlyph = "UnsupportedShapeGlyph";

    /// <summary>What shows the danger of a row's value while it is unsafe, in the template for one.</summary>
    public const string PropertyDanger = "PropertyDanger";

    /// <summary>A row's description, beside <see cref="LinkifiedText"/> and <see cref="SecondaryText"/>.</summary>
    public const string PropertyDescription = "PropertyDescription";

    /// <summary>What holds a row's editor, disabled while the row cannot be edited.</summary>
    public const string PropertyInput = "PropertyInput";

    /// <summary>The check box of a boolean's editor.</summary>
    public const string BooleanInput = "BooleanInput";

    /// <summary>What shows a boolean's status beside its check box, in the template for one.</summary>
    public const string PropertyStatus = "PropertyStatus";

    /// <summary>The text box of a string's editor.</summary>
    public const string StringInput = "StringInput";

    /// <summary>The text box of a path's editor.</summary>
    public const string PathInput = "PathInput";

    /// <summary>The button of a path's editor that browses for one.</summary>
    public const string BrowseButton = "BrowseButton";

    /// <summary>The combo box of an enumeration that takes its own values alone.</summary>
    public const string StrictEnumInput = "StrictEnumInput";

    /// <summary>A value in the list of <see cref="StrictEnumInput"/>.</summary>
    public const string StrictEnumOption = "StrictEnumOption";

    /// <summary>The auto-complete box of an enumeration that takes other values too.</summary>
    public const string FreeFormEnumInput = "FreeFormEnumInput";

    /// <summary>A value in the list of <see cref="FreeFormEnumInput"/>.</summary>
    public const string FreeFormEnumOption = "FreeFormEnumOption";

    /// <summary>The button, ▾, that shows every value of an enumeration that takes other values too.</summary>
    public const string SuggestionsButton = "SuggestionsButton";

    /// <summary>The numeric box of a number's editor.</summary>
    public const string NumberInput = "NumberInput";

    /// <summary>An item in a list's editor.</summary>
    public const string ArrayItemLabel = "ArrayItemLabel";

    /// <summary>The button, ×, that takes an item out of a list's editor.</summary>
    public const string RemoveButton = "RemoveButton";

    /// <summary>The text box in which a list's editor takes a new item.</summary>
    public const string NewItemInput = "NewItemInput";

    /// <summary>The button that adds the new item to a list's editor.</summary>
    public const string AddButton = "AddButton";

    /// <summary>The expander of an object's editor, which holds a row for each of its settings.</summary>
    public const string ObjectExpander = "ObjectExpander";

    /// <summary>What shows the scope a row inherits its value from, in the template for one.</summary>
    public const string InheritedScope = "InheritedScope";

    /// <summary>The value a row inherits, beside <see cref="SecondaryText"/>.</summary>
    public const string InheritedValue = "InheritedValue";

    // What more than one control or part carries.

    /// <summary>Muted text, <see cref="EditorColors.SecondaryTextBrush"/>.</summary>
    public const string SecondaryText = "SecondaryText";

    /// <summary>
    /// A <see cref="Controls.LinkifiedTextBlock"/>, a text that shows its addresses as links: it colours nothing, and a
    /// host's style reaches the package's text alone by it, as <c>TextBlock.LinkifiedText</c>.
    /// </summary>
    public const string LinkifiedText = "LinkifiedText";

    /// <summary>A link, <see cref="EditorColors.LinkBrush"/>.</summary>
    public const string Link = "Link";

    /// <summary>A link once visited, beside <see cref="Link"/>: <see cref="EditorColors.VisitedBrush"/>.</summary>
    public const string Visited = "Visited";

    /// <summary>An environment variable's name, <see cref="EditorColors.EnvVarBrush"/>.</summary>
    public const string EnvVar = "EnvVar";

    /// <summary>
    /// A <see cref="Controls.TipCell"/>, a cell whose tooltip covers it whole: it colours nothing, and a host's style
    /// reaches the package's cell alone by it, as <c>ContentControl.TipCell</c>.
    /// </summary>
    public const string TipCell = "TipCell";

    /// <summary>
    /// A <see cref="Controls.JsonHighlightBlock"/>, a scrolling view of highlighted JSON: it colours nothing, and a host's
    /// style reaches the package's view alone by it, as <c>ScrollViewer.JsonHighlight</c>.
    /// </summary>
    public const string JsonHighlight = "JsonHighlight";

    /// <summary>
    /// The text inside a <see cref="Controls.JsonHighlightBlock"/>: it colours nothing itself, the classes of its runs do,
    /// and a host's style reaches it alone as <c>SelectableTextBlock.JsonHighlightText</c>.
    /// </summary>
    public const string JsonHighlightText = "JsonHighlightText";

    /// <summary>
    /// The menu <see cref="Behaviors.CopyValue"/> gives a grid that has none: it colours nothing, and a host's style
    /// reaches it alone as <c>ContextMenu.CopyValueMenu</c>.
    /// </summary>
    public const string CopyValueMenu = "CopyValueMenu";

    /// <summary>A key in highlighted JSON, <see cref="EditorColors.JsonKeyBrush"/>.</summary>
    public const string JsonKey = "JsonKey";

    /// <summary>A string in highlighted JSON, <see cref="EditorColors.JsonStringBrush"/>.</summary>
    public const string JsonString = "JsonString";

    /// <summary>A number in highlighted JSON, <see cref="EditorColors.JsonNumberBrush"/>.</summary>
    public const string JsonNumber = "JsonNumber";

    /// <summary><c>true</c>, <c>false</c> or <c>null</c> in highlighted JSON, <see cref="EditorColors.JsonKeywordBrush"/>.</summary>
    public const string JsonKeyword = "JsonKeyword";

    /// <summary>What carries a critical severity, <see cref="EditorColors.AppSeverityCriticalBrush"/>.</summary>
    public const string SeverityCritical = "SeverityCritical";

    /// <summary>What carries a severity that calls for caution, <see cref="EditorColors.AppSeverityCautionBrush"/>.</summary>
    public const string SeverityCaution = "SeverityCaution";

    /// <summary>What carries an informational severity, <see cref="EditorColors.AppSeverityInfoBrush"/>.</summary>
    public const string SeverityInfo = "SeverityInfo";

    /// <summary>What carries a neutral severity, <see cref="EditorColors.AppSeverityNeutralBrush"/>.</summary>
    public const string SeverityNeutral = "SeverityNeutral";

    /// <summary>
    /// A severity's glyph, whatever its severity: it colours nothing itself, the class of the severity beside it does,
    /// and a host's style by it reaches the glyph alone.
    /// </summary>
    public const string SeverityGlyph = "SeverityGlyph";

    /// <summary>
    /// The outline and the tint of a danger's banner, beside the class of its severity, whose colour the line of each
    /// takes: the outline shows it, and the tint is filled with it, at the opacity
    /// <see cref="Templates.DangerAssessmentTemplate.TintAlpha"/>.
    /// </summary>
    public const string DangerBanner = "DangerBanner";

    /// <summary>
    /// The word of a tri-state value, whatever the value: it colours nothing itself, the class of the value beside it
    /// does, and a host's style by it reaches the word alone.
    /// </summary>
    public const string BooleanStatus = "BooleanStatus";

    /// <summary>The word a true value shows, <see cref="EditorColors.BoolEnabled"/>.</summary>
    public const string StatusEnabled = "StatusEnabled";

    /// <summary>The word a false value shows, <see cref="EditorColors.BoolDisabled"/>.</summary>
    public const string StatusDisabled = "StatusDisabled";

    /// <summary>The word a value set nowhere shows, <see cref="EditorColors.BoolUnset"/>.</summary>
    public const string StatusUnset = "StatusUnset";

    /// <summary>
    /// A scope's badge, <see cref="EditorColors.ScopeBadgeBrush"/>. Beside it the badge carries the class of its scope's
    /// id, <c>Scope-user</c> for the id <c>user</c>, by which a host colours the scope in a style of its own; no
    /// constant names that one, since the ids are the host's.
    /// </summary>
    public const string ScopeBadge = "ScopeBadge";

    /// <summary>The label on a scope's badge, <see cref="EditorColors.ScopeBadgeTextBrush"/>.</summary>
    public const string ScopeBadgeLabel = "ScopeBadgeLabel";

    /// <summary>
    /// Gives an element the class of the severity it is set to, and takes the other severities' away; null takes them
    /// all away. For a host's own element coloured by severity: the palette's styles set the foreground of what
    /// carries a severity's class, a text block's and a content control's among them.
    /// </summary>
    public static readonly AttachedProperty<AppSeverity?> SeverityProperty =
        AvaloniaProperty.RegisterAttached<StyledElement, AppSeverity?>("Severity", typeof(EditorClasses));

    private static readonly string[] SeverityClasses = [SeverityCritical, SeverityCaution, SeverityInfo, SeverityNeutral];

    static EditorClasses()
    {
        SeverityProperty.Changed.AddClassHandler<StyledElement>(OnSeverityChanged);
    }

    /// <summary>The severity <paramref name="element"/> carries the class of, or null.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Its severity, or null.</returns>
    public static AppSeverity? GetSeverity(StyledElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element.GetValue(SeverityProperty);
    }

    /// <summary>Gives <paramref name="element"/> the class of <paramref name="value"/>, and takes the others away.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">Its severity, or null for none.</param>
    public static void SetSeverity(StyledElement element, AppSeverity? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(SeverityProperty, value);
    }

    /// <summary>The class of <paramref name="severity"/>.</summary>
    /// <param name="severity">A severity.</param>
    /// <returns>One of <see cref="SeverityCritical"/>, <see cref="SeverityCaution"/>, <see cref="SeverityInfo"/> and
    /// <see cref="SeverityNeutral"/>, the last for a value the enum does not declare too, whose glyph and size are
    /// <see cref="AppSeverity.Neutral"/>'s.</returns>
    internal static string ClassOf(AppSeverity severity) => severity switch
    {
        AppSeverity.Critical => SeverityCritical,
        AppSeverity.Caution => SeverityCaution,
        AppSeverity.Info => SeverityInfo,
        var _ => SeverityNeutral,
    };

    private static void OnSeverityChanged(StyledElement element, AvaloniaPropertyChangedEventArgs change)
    {
        string? given = change.NewValue is AppSeverity severity && Enum.IsDefined(severity) ? ClassOf(severity) : null;
        foreach (string name in SeverityClasses)
        {
            element.Classes.Set(name, name == given);
        }
    }
}
