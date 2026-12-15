using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Media;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Templates;

/// <summary>
/// What an <see cref="IEditorScope"/> shows wherever a control presents one: a badge holding the scope's
/// <see cref="IEditorScope.DisplayName"/> (<c>plans/00010</c>, decision 6).
/// </summary>
/// <remarks>
/// <para>
/// The badge is a <see cref="Border"/> of the style class <see cref="EditorClasses.ScopeBadge"/> and its label a
/// <see cref="TextBlock"/> of <see cref="EditorClasses.ScopeBadgeLabel"/>. The badge carries the class of its scope's
/// <see cref="IEditorScope.Id"/> too, <c>Scope-</c> and then the id, by which a host colours each of its scopes in a
/// style of its own, added after the include:
/// </para>
/// <code>
/// &lt;Style Selector="Border.Scope-user"&gt;
///     &lt;Setter Property="Background" Value="#1565C0" /&gt;
/// &lt;/Style&gt;
/// </code>
/// <para>
/// A screen reader reads the label's own text; the badge, which is in neither automation view, is named by it, the name a
/// button or a list item that shows a scope takes.
/// </para>
/// <para>
/// <c>Themes/Editors.axaml</c> puts one at the end of the data templates of the application or the control whose styles
/// it joins, so a template the host declares there, or nearer the value, is found first. It builds new content for each
/// value and recycles none.
/// </para>
/// </remarks>
public sealed class EditorScopeTemplate : IDataTemplate
{
    /// <inheritdoc />
    public bool Match(object? data) => data is IEditorScope;

    /// <inheritdoc />
    public Control? Build(object? param)
    {
        if (param is not IEditorScope scope)
        {
            return null;
        }

        TextBlock label = new() { Text = scope.DisplayName, FontSize = 10, FontWeight = FontWeight.Bold };
        label.Classes.Add(EditorClasses.ScopeBadgeLabel);
        Border badge = new() { CornerRadius = new CornerRadius(4), Padding = new Thickness(6, 2), Child = label };
        badge.Classes.AddRange([EditorClasses.ScopeBadge, $"Scope-{scope.Id}"]);
        AutomationProperties.SetName(badge, scope.DisplayName);
        return badge;
    }
}
