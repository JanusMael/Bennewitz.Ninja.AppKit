using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Templates;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;
using Bennewitz.Ninja.ScopedEditors.ViewModels;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Templates;

/// <summary>
/// What a <see cref="BooleanStatus"/> shows wherever a control presents one: its word, in its value's colour
/// (<c>plans/00010</c>, decision 6).
/// </summary>
/// <remarks>
/// <para>
/// The word is the host's, <see cref="WrapperStrings.LabelStatusEnabled"/>, <see cref="WrapperStrings.LabelStatusDisabled"/>
/// or <see cref="WrapperStrings.LabelStatusUnset"/>, read when the content is built, in a <see cref="TextBlock"/> of the style
/// classes <see cref="EditorClasses.BooleanStatus"/> and its value's. Its font size and weight are bound to those its
/// content inherits, so whatever presents a status sets both, and a host's style for every <see cref="TextBlock"/>, which
/// replaces a value a text only inherits, changes neither. A screen reader reads the word's own text; the panel that holds
/// it, which is in neither automation view, is named by the word, the name a button or a list item that shows a status
/// takes.
/// </para>
/// <para>
/// <c>Themes/Editors.axaml</c> puts one at the end of the data templates of the application or the control whose styles
/// it joins, so a template the host declares there, or nearer the value, is found first. It builds new content for each
/// value and recycles none. A value the enum does not declare is shown as <see cref="BooleanStatus.Unset"/> is.
/// </para>
/// </remarks>
public sealed class BooleanStatusTemplate : IDataTemplate
{
    /// <inheritdoc />
    public bool Match(object? data) => data is BooleanStatus;

    /// <inheritdoc />
    public Control? Build(object? param)
    {
        if (param is not BooleanStatus status)
        {
            return null;
        }

        (string text, string ofValue) = status switch
        {
            BooleanStatus.Enabled => (WrapperStrings.LabelStatusEnabled, EditorClasses.StatusEnabled),
            BooleanStatus.Disabled => (WrapperStrings.LabelStatusDisabled, EditorClasses.StatusDisabled),
            var _ => (WrapperStrings.LabelStatusUnset, EditorClasses.StatusUnset),
        };

        TextBlock word = new() { Text = text };
        word.Classes.AddRange([EditorClasses.BooleanStatus, ofValue]);
        Panel root = new() { Children = { word } };
        word.Bind(TextBlock.FontSizeProperty, root.GetObservable(TextElement.FontSizeProperty));
        word.Bind(TextBlock.FontWeightProperty, root.GetObservable(TextElement.FontWeightProperty));
        AutomationProperties.SetName(root, text);
        return root;
    }
}
