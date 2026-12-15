using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;

/// <summary>
/// A stretch-filling, transparent ContentControl for DataGrid cell templates.
/// Setting <see cref="Tip"/> exposes a tooltip over the entire cell background, not
/// just the text-glyph hit region, matching the pattern used in EnvironmentEditorView.
/// </summary>
/// <remarks>
/// <para>
/// ⚠ <b>Lives here, not in an app, because both apps' Backup pages need it.</b> It was
/// <c>ClaudeForge.Controls.TipCell</c> until OpenCodeForge grew a Backup / Restore grid of its
/// own; the two products cannot reference each other, so the alternatives were a second copy or
/// this move. Nothing about it is product-shaped — it is a <see cref="ContentControl"/> that
/// forwards one property to <see cref="ToolTip"/>.
/// </para>
/// <para>
/// To Avalonia's styling it is a <see cref="ContentControl"/>, its style key: a style naming
/// <c>TipCell</c> selects nothing, and a host's selects it alone as <c>ContentControl.TipCell</c>.
/// ⚠ Its transparent fill, which takes the pointer over the whole cell, is its default value, so a
/// host's style that gives every <see cref="ContentControl"/> a background replaces it.
/// </para>
/// </remarks>
public sealed class TipCell : ContentControl
{
    /// <summary>Identifies the <see cref="Tip"/> styled property.</summary>
    public static readonly StyledProperty<object?> TipProperty =
        AvaloniaProperty.Register<TipCell, object?>(nameof(Tip));

    /// <summary>The tooltip content forwarded to <see cref="ToolTip"/>.</summary>
    public object? Tip
    {
        get => GetValue(TipProperty);
        set => SetValue(TipProperty, value);
    }

    static TipCell()
    {
        BackgroundProperty.OverrideDefaultValue<TipCell>(EditorColors.NoFill);
        HorizontalAlignmentProperty.OverrideDefaultValue<TipCell>(HorizontalAlignment.Stretch);
        VerticalAlignmentProperty.OverrideDefaultValue<TipCell>(VerticalAlignment.Stretch);
        HorizontalContentAlignmentProperty.OverrideDefaultValue<TipCell>(HorizontalAlignment.Stretch);
        VerticalContentAlignmentProperty.OverrideDefaultValue<TipCell>(VerticalAlignment.Stretch);
        PaddingProperty.OverrideDefaultValue<TipCell>(new Thickness(0));
        TipProperty.Changed.AddClassHandler<TipCell>((cell, e) =>
            ToolTip.SetTip(cell, e.NewValue));
    }

    /// <summary>Builds the cell, of the style class <see cref="EditorClasses.TipCell"/>.</summary>
    public TipCell()
    {
        Classes.Add(EditorClasses.TipCell);
    }

    /// <inheritdoc />
    protected override Type StyleKeyOverride => typeof(ContentControl);
}