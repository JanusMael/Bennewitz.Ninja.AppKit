using System.Collections.Specialized;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Diagnostics;
using Avalonia.VisualTree;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

/// <summary>
/// The wrapper's helper: gives the interactive parts a theme writes what no style of the package's can give them
/// (<c>plans/00010</c>, decision 9).
/// </summary>
/// <remarks>
/// <para>
/// <b>Everywhere</b>, a host's controls outside the package's rows among them, the six parts whose peers read as nothing, or
/// as a type's name, take a name as their control's template is applied: a spinner's two buttons, a tree item's chevron, the
/// box inside a numeric and an auto-complete box, and an expander's header.
/// </para>
/// <para>
/// <b>In a row</b>, a control <see cref="Controls.PropertyEditorWrapper.IsRowProperty"/> marks, as each wrapper marks itself,
/// every part <see cref="EditorPartKind"/> lists takes its name, its tooltip and its automation id from an
/// <see cref="EditorRowPass"/>. The package's own controls are given theirs by <c>Themes/EditorControls.axaml</c>, whose
/// styles outrank what is given here, so a pass finds them set. A style cannot count, nor reach a control the package
/// neither declares nor builds without taking the place of what its host set, which is why these come from here.
/// </para>
/// <para>
/// A row asks for a pass, one for however many events, as a control that has parts, a part or a text comes to it, and as one
/// that has parts or a text leaves it, which <see cref="RowProperty"/> tells: a template applied, a container prepared, a grid's
/// editing box shown and a column header built each bring some. It is told besides of a popup opened, a flyout closed, an item's
/// header changed, a child moved, a grid's row or group loaded again, an id changed and the row's data changed, none of which
/// brings a control, and of what stays in the row and is shown only in turn, as what a tab, a page, a carousel or a list of
/// controls holds is. A button Fluent puts in a text box, as it does each time the box takes the focus, changes no other part's
/// number, and is given what the last pass made for it without another.
/// </para>
/// <para>
/// It hears them through handlers registered once in the process, as the first wrapper is built, a control is first marked a
/// row, or <c>Themes/AccessibilityNames.axaml</c> is first built.
/// </para>
/// </remarks>
internal static class EditorParts
{
    /// <summary>
    /// The row a control is in, inherited from the control marked, so that it reaches all the row holds: what a popup shows, a
    /// flyout's and a context menu's content while it is open, and a control its host hides. A row inside a row has its own.
    /// </summary>
    internal static readonly AttachedProperty<EditorRow?> RowProperty =
        AvaloniaProperty.RegisterAttached<Control, EditorRow?>("Row", typeof(EditorParts), inherits: true);

    private static readonly AttachedProperty<IReadOnlyList<Control>?> NamedPartsProperty =
        AvaloniaProperty.RegisterAttached<Control, IReadOnlyList<Control>?>("NamedParts", typeof(EditorParts));

    private static readonly AttachedProperty<bool> IsHeardProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("IsHeard", typeof(EditorParts));

    private static readonly Lock Gate = new();
    private static IDisposable[]? _registered;

    /// <summary>Starts to hear what a row and the six names need to, once in the process.</summary>
    internal static void Register()
    {
        lock (Gate)
        {
            _registered ??=
            [
                TemplatedControl.TemplateAppliedEvent.AddClassHandler<TemplatedControl>(OnTemplateApplied),
                RowProperty.Changed.AddClassHandler<Control>(OnRowChanged),
                Popup.IsOpenProperty.Changed.AddClassHandler<Popup>(OnPopupOpenChanged),
                AutomationProperties.AutomationIdProperty.Changed.AddClassHandler<Control>(OnIdChanged),
                HeaderedItemsControl.HeaderProperty.Changed.AddClassHandler<TreeViewItem>(static (item, _) => ConcernPartsOf(item)),
                ContentControl.ContentProperty.Changed.AddClassHandler<TableViewColumnHeader>(static (header, _) => ConcernPartsOf(header)),
                Visual.VisualParentProperty.Changed.AddClassHandler<Control>(OnVisualParentChanged),
                Visual.IsVisibleProperty.Changed.AddClassHandler<Control>(OnVisibleChanged),
            ];
        }
    }

    /// <summary>Hears nothing any more, as before the first <see cref="Register"/>: the next registers anew.</summary>
    internal static void ResetForTests()
    {
        lock (Gate)
        {
            foreach (IDisposable registration in _registered ?? [])
            {
                registration.Dispose();
            }

            _registered = null;
        }
    }

    /// <summary>Makes <paramref name="control"/> a property's row, or no row any more.</summary>
    internal static void MarkRow(Control control, bool isRow)
    {
        if (isRow)
        {
            Register();
            control.SetValue(RowProperty, new EditorRow(control));
        }
        else
        {
            control.GetValue(RowProperty)?.End(control);
            control.ClearValue(RowProperty);
        }
    }

    /// <summary>Asks the row <paramref name="item"/> is in, if any, to give the item's own parts what they take anew.</summary>
    internal static void ConcernPartsOf(Control item) => item.GetValue(RowProperty)?.Concern(item, allInIt: false);

    /// <summary>
    /// Hears from now on what moves in <paramref name="control"/> without a control that joins the row: a grid's rows and groups,
    /// which it keeps and loads again, and a panel's children.
    /// </summary>
    internal static void Hear(Control control)
    {
        if (control.GetValue(IsHeardProperty))
        {
            return;
        }

        control.SetValue(IsHeardProperty, true);
        switch (control)
        {
            case DataGrid grid:
                grid.LoadingRow += static (sender, e) => RowOf(sender)?.Concern(e.Row, allInIt: true);
                grid.LoadingRowGroup += static (sender, e) => RowOf(sender)?.Concern(e.RowGroupHeader, allInIt: true);

                // One it drops it hides and keeps, so that nothing leaves the row, and those after it count without it.
                grid.UnloadingRow += static (sender, _) => RowOf(sender)?.Schedule();
                grid.UnloadingRowGroup += static (sender, _) => RowOf(sender)?.Schedule();
                break;
            case Panel panel:
                panel.Children.CollectionChanged += OnChildrenChanged;
                break;
        }
    }

    private static EditorRow? RowOf(object? control) => (control as Control)?.GetValue(RowProperty);

    /// <remarks>A child that comes or goes tells its row itself.</remarks>
    private static void OnChildrenChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e is { Action: NotifyCollectionChangedAction.Move, NewItems: { } moved })
        {
            foreach (Control child in moved.OfType<Control>())
            {
                RowOf(child.GetVisualParent())?.Concern(child, allInIt: true);
            }
        }
    }

    private static void OnTemplateApplied(TemplatedControl control, TemplateAppliedEventArgs e)
    {
        if (control is not (NumericUpDown or ButtonSpinner or AutoCompleteBox or Expander or TreeViewItem) ||
            EditorPartKind.Of(control) is not { } kind)
        {
            return;
        }

        foreach (Control earlier in control.GetValue(NamedPartsProperty) ?? [])
        {
            GivenPart.Of(earlier).TakeNameBack();
        }

        List<Control> named = [];
        foreach (EditorPart part in kind.Parts)
        {
            if (part is { NamedEverywhere: true, TemplateName: { } name } && e.NameScope.Find(name) is Control found && part.Is(found))
            {
                GivenPart.Of(found).GiveName(part, control);
                named.Add(found);
            }
        }

        control.SetValue(NamedPartsProperty, named);
    }

    private static void OnRowChanged(Control control, AvaloniaPropertyChangedEventArgs e)
    {
        GivenPart.Find(control)?.LeaveRow();
        (e.OldValue as EditorRow)?.Forget(control);
        (e.NewValue as EditorRow)?.Welcome(control);
    }

    /// <remarks>
    /// What a tab or a page holds stays its logical child while another is shown, and so stays in the row. What a popup shows is
    /// counted open or closed, and <see cref="OnPopupOpenChanged"/> hears of it.
    /// </remarks>
    private static void OnVisualParentChanged(Control control, AvaloniaPropertyChangedEventArgs e)
    {
        if (control.Parent is not Popup)
        {
            RowOf(control)?.Turn(control);
        }
    }

    /// <remarks>
    /// A list that virtualizes its items, as a carousel does, hides one that is a control itself while it is out of view, and keeps it
    /// in its panel. What a host hides keeps its place.
    /// </remarks>
    private static void OnVisibleChanged(Control control, AvaloniaPropertyChangedEventArgs e)
    {
        if (control.GetVisualParent() is VirtualizingPanel)
        {
            RowOf(control)?.Turn(control);
        }
    }

    private static void OnIdChanged(Control control, AvaloniaPropertyChangedEventArgs e)
    {
        if (!GivenPart.IsGivingId)
        {
            control.GetValue(RowProperty)?.Schedule();
        }
    }

    private static void OnPopupOpenChanged(Popup popup, AvaloniaPropertyChangedEventArgs e)
    {
        if (popup.Child is not { } content || content is ToolTip || content.GetValue(RowProperty) is not { } row)
        {
            return;
        }

        // A popup a template or a view holds is found where it is. A flyout's and a context menu's is in no visual tree, its
        // parent the control it was opened on.
        Control? target = popup.GetVisualParent() is null ? popup.Parent as Control : null;
        if (target is not null && IsThemes(content, target))
        {
            return;
        }

        if (e.NewValue is true)
        {
            if (target is not null)
            {
                row.Remember(popup, target);
            }

            row.Concern(content, allInIt: true);
        }
        else if (target is not null)
        {
            // Once closed, a flyout is on no control, and the row holds what it showed no longer.
            row.Schedule();
        }
    }

    /// <summary>
    /// Whether <paramref name="content"/> is the context menu a theme gives <paramref name="target"/>, which stays the theme's
    /// (<c>plans/00010</c>, Limits): one instance, shared by every control of its type, with ids and words of its own.
    /// </summary>
    /// <remarks>
    /// Both themes give one to a text box, to selectable text and to a scroll bar, through a style, where a host sets its own on
    /// the control. One a host gives such a control through a style is taken for the theme's: nothing tells the two apart.
    /// </remarks>
    private static bool IsThemes(Control content, Control target)
    {
        if (target is not (TextBox or SelectableTextBlock or ScrollBar))
        {
            return false;
        }

        AvaloniaProperty? menu = content switch
        {
            MenuFlyoutPresenter presenter when target.ContextFlyout is MenuFlyout flyout && ReferenceEquals(presenter.ItemsSource, flyout.Items) =>
                Control.ContextFlyoutProperty,
            ContextMenu when ReferenceEquals(target.ContextMenu, content) => Control.ContextMenuProperty,
            _ => null,
        };
        return menu is not null && target.GetDiagnostic(menu).Priority != BindingPriority.LocalValue;
    }
}
