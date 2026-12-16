using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;
using Bennewitz.Ninja.ScopedEditors.ViewModels;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;

/// <summary>
/// A chrome control that wraps any <see cref="ScopedEditors.ViewModels.PropertyEditorViewModel"/>:
/// renders the property name, scope badge, override indicator, lock icon, reset button,
/// description, and delegates the actual input control to a DataTemplate.
/// Specialized editor types not listed in the built-in DataTemplates fall through to
/// <see cref="DataTemplates"/> so host applications can
/// register their own templates.
/// </summary>
/// <remarks>
/// It carries the class <see cref="EditorClasses.PropertyEditor"/>, and each of its parts a class of its own, by which a
/// host's style selects it: <c>.PropertyEditor Button.ResetButton</c>. Its style key is its own type, as any user
/// control's is, so a selector for a <c>UserControl</c> passes it over.
/// </remarks>
public partial class PropertyEditorWrapper : UserControl
{
    /// <summary>
    /// Marks a control as a property's row, which each wrapper does to itself: a host's own copy of the wrapper sets it on its
    /// root, <c>PropertyEditorWrapper.IsRow="True"</c>.
    /// </summary>
    /// <remarks>
    /// In a row, each interactive part that a theme's template writes in one of Avalonia's own controls, the clear button of a
    /// text box or a scroll bar's thumb, takes a name, a tooltip and an automation id where nothing has set them. Its id is that
    /// of the nearest control above it that has one, then its role, <c>#clear</c>; where no control in the row has one, the
    /// <see cref="PropertyEditorViewModel.Path"/> of the row's data comes first, and with other data the part takes no id. A row
    /// inside another gives its own.
    /// </remarks>
    public static readonly AttachedProperty<bool> IsRowProperty =
        AvaloniaProperty.RegisterAttached<PropertyEditorWrapper, Control, bool>("IsRow");

    static PropertyEditorWrapper() =>
        IsRowProperty.Changed.AddClassHandler<Control>(static (control, e) => EditorParts.MarkRow(control, e.GetNewValue<bool>()));

    /// <summary>Create a new <see cref="PropertyEditorWrapper"/>.</summary>
    public PropertyEditorWrapper()
    {
        Classes.Add(EditorClasses.PropertyEditor);
        SetIsRow(this, true);
        InitializeComponent();
    }

    /// <summary>Whether <paramref name="control"/> is marked a property's row.</summary>
    public static bool GetIsRow(Control control) => control.GetValue(IsRowProperty);

    /// <summary>Marks <paramref name="control"/> a property's row, or takes the mark away.</summary>
    public static void SetIsRow(Control control, bool value) => control.SetValue(IsRowProperty, value);

    private void OnItemPrepared(object? sender, ContainerPreparedEventArgs e) => NumberItem(sender, e.Container, e.Index);

    /// <remarks>
    /// Raised for each container after an item that comes or goes, so for each whose place among its equals may have
    /// changed: an item replaced or moved is taken out and then put in.
    /// </remarks>
    private void OnItemMoved(object? sender, ContainerIndexChangedEventArgs e) => NumberItem(sender, e.Container, e.NewIndex);

    private static void NumberItem(object? sender, Control container, int index)
    {
        if (sender is ItemsControl items)
        {
            string item = container.DataContext as string ?? string.Empty;
            int before = items.ItemsView.Take(index).Count(other => string.Equals(other as string ?? string.Empty, item, StringComparison.Ordinal));
            EditorAutomationIds.SetRole(container, EditorAutomationIds.Numbered(EditorAutomationIds.Remove, before + 1, item));
        }
    }

    /// <summary>
    /// Takes the item of the × button pressed out of its list, the item itself and not the first one equal to it.
    /// </summary>
    /// <remarks>
    /// A handler and no command in the markup: the template's own context is the item, and the index of its container is
    /// the items control's to give.
    /// </remarks>
    private void OnRemoveItem(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button &&
            button.FindAncestorOfType<ContentPresenter>() is { } container &&
            button.FindAncestorOfType<ItemsControl>() is { DataContext: StringArrayPropertyEditorViewModel vm } items)
        {
            vm.RemoveItemAtCommand.Execute(items.IndexFromContainer(container));
        }
    }

    /// <summary>
    /// Handles the ▾ chevron next to a free-form enum AutoCompleteBox.
    /// Walks from the Button to its sibling AutoCompleteBox (named "FreeFormBox")
    /// through the parent StackPanel, focuses it, and opens its dropdown. With
    /// <c>MinimumPrefixLength="0"</c> the full option list shows even when the
    /// text field is empty — giving the control a discoverable dropdown
    /// affordance without sacrificing free-form typing.
    /// </summary>
    private void OnEnumDropdownToggleClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button button)
        {
            return;
        }

        // The StackPanel parent holds [AutoCompleteBox, Button] — find the sibling.
        StackPanel? stack = button.GetVisualAncestors().OfType<StackPanel>().FirstOrDefault();
        AutoCompleteBox? autoComplete = stack?
                                        .GetVisualDescendants()
                                        .OfType<AutoCompleteBox>()
                                        .FirstOrDefault(a => a.Name == "FreeFormBox");

        if (autoComplete is null)
        {
            return;
        }

        // Show the FULL list when the chevron is clicked, not
        // the substring-filtered subset.  Pre-fix behaviour: AutoCompleteBox
        // uses its current Text as the filter, so after the user picked a
        // value (e.g. a long model id), clicking the chevron showed only
        // entries containing that string — usually just the one already
        // selected.  Surprising to a user who isn't typing.
        //
        // Fix: temporarily swap FilterMode to None ("no filter, all items
        // returned" per Avalonia docs), open the dropdown, and restore the
        // original FilterMode when the dropdown closes.  Typing-to-filter
        // (the AutoCompleteBox's primary affordance) still works because the
        // original Contains mode is restored before the user's next keystroke.
        AutoCompleteFilterMode originalMode = autoComplete.FilterMode;
        autoComplete.FilterMode = AutoCompleteFilterMode.None;

        EventHandler? restore = null;
        restore = (_, _) =>
        {
            autoComplete.FilterMode = originalMode;
            if (restore is not null)
            {
                autoComplete.DropDownClosed -= restore;
            }
        };
        autoComplete.DropDownClosed += restore;

        autoComplete.Focus();
        autoComplete.IsDropDownOpen = true;
    }
}