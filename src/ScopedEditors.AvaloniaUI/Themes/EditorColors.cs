using Avalonia.Media;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

/// <summary>
/// The palette's keys: every colour the package shows, each declared by <c>Themes/EditorColors.axaml</c> for Light,
/// for Dark and, with the Light values, for Default (<c>plans/00010</c>, decision 3).
/// </summary>
/// <remarks>
/// <para>
/// A host replaces a colour by declaring its key among its application's resources, in its own theme dictionaries for a
/// colour of each theme, since an application reads its own resources before its styles'. It recolours one part
/// alone by a style of its own for that part's class, one of <see cref="EditorClasses"/>, added after the include.
/// </para>
/// <para>
/// Each constant is its key, the key's name being the constant's with its <c>LE.</c> prefix, but for the severity and
/// heading keys, which keep the names hosts already declare. Nothing in the package looks a key up in C#: the
/// palette's styles alone read them, by class (decision 4).
/// </para>
/// </remarks>
public static class EditorColors
{
    /// <summary>A link's text.</summary>
    public const string LinkBrush = "LE.LinkBrush";

    /// <summary>A visited link's text.</summary>
    public const string VisitedBrush = "LE.VisitedBrush";

    /// <summary>An environment variable's name, in a description and through <see cref="EnvVarNameToBrush"/>.</summary>
    public const string EnvVarBrush = "LE.EnvVarBrush";

    /// <summary>The word a true value shows.</summary>
    public const string BoolEnabled = "LE.BoolEnabled";

    /// <summary>The word a false value shows.</summary>
    public const string BoolDisabled = "LE.BoolDisabled";

    /// <summary>The word a value set nowhere shows.</summary>
    public const string BoolUnset = "LE.BoolUnset";

    /// <summary>A host's warning or problem text; nothing in the package shows it.</summary>
    public const string DangerText = "LE.DangerText";

    /// <summary>The border of a host's warning banner; nothing in the package shows it.</summary>
    public const string DangerBorder = "LE.DangerBorder";

    /// <summary>The label of the badge that marks a setting new.</summary>
    public const string AccentBrush = "LE.AccentBrush";

    /// <summary>The fill of the badge that marks a setting new.</summary>
    public const string AccentBackgroundBrush = "LE.AccentBackgroundBrush";

    /// <summary>A critical setting's glyph, its banner's outline and tint, and text given its severity.</summary>
    public const string AppSeverityCriticalBrush = "AppSeverityCriticalBrush";

    /// <summary>A setting's glyph that calls for caution, its banner's outline and tint, and text given its severity.</summary>
    public const string AppSeverityCautionBrush = "AppSeverityCautionBrush";

    /// <summary>An informational setting's glyph, its banner's outline and tint, and text given its severity.</summary>
    public const string AppSeverityInfoBrush = "AppSeverityInfoBrush";

    /// <summary>A neutral setting's glyph, its banner's outline and tint, and text given its severity.</summary>
    public const string AppSeverityNeutralBrush = "AppSeverityNeutralBrush";

    /// <summary>A row's property name.</summary>
    public const string AppPropertyHeadingBrush = "AppPropertyHeadingBrush";

    /// <summary>The fill behind a row's property name.</summary>
    public const string AppPropertyHeadingBackgroundBrush = "AppPropertyHeadingBackgroundBrush";

    /// <summary>Muted text: a description, the word that marks a value overridden, and an inherited value.</summary>
    public const string SecondaryTextBrush = "LE.SecondaryTextBrush";

    /// <summary>The line below each row.</summary>
    public const string RowDividerBrush = "LE.RowDividerBrush";

    /// <summary>A scope's badge, unless a host colours the scope by the class of its id.</summary>
    public const string ScopeBadgeBrush = "LE.ScopeBadgeBrush";

    /// <summary>The label on a scope's badge.</summary>
    public const string ScopeBadgeTextBrush = "LE.ScopeBadgeTextBrush";

    /// <summary>A key in highlighted JSON.</summary>
    public const string JsonKeyBrush = "LE.JsonKeyBrush";

    /// <summary>A string in highlighted JSON.</summary>
    public const string JsonStringBrush = "LE.JsonStringBrush";

    /// <summary>A number in highlighted JSON.</summary>
    public const string JsonNumberBrush = "LE.JsonNumberBrush";

    /// <summary><c>true</c>, <c>false</c> and <c>null</c> in highlighted JSON.</summary>
    public const string JsonKeywordBrush = "LE.JsonKeywordBrush";

    /// <summary>
    /// The key of the package's <see cref="Converters.EnvVarNameToBrushConverter"/>, which the palette declares outside
    /// its theme dictionaries, its brush taken from <see cref="EnvVarBrush"/>; a host binds it as
    /// <c>{StaticResource LE.EnvVarNameToBrush}</c>. A converter, not a colour (decision 5).
    /// </summary>
    public const string EnvVarNameToBrush = "LE.EnvVarNameToBrush";

    /// <summary>
    /// The fill of what paints nothing and still takes the pointer: transparent, since a null fill takes no pointer.
    /// <see cref="Controls.TipCell"/>'s default, which any style of a host's replaces, and the fill of a description's
    /// links and of the text in a <see cref="Controls.JsonHighlightBlock"/>.
    /// </summary>
    public static IBrush NoFill => Brushes.Transparent;
}
