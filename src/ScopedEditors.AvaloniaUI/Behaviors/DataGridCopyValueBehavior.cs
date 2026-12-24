using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Logging;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Behaviors;

/// <summary>
/// Attached behaviour that adds a "Copy value" context-menu item to any DataGrid.
/// Opt-in per DataGrid: <c>behaviors:CopyValue.IsEnabled="True"</c>.
/// If the DataGrid already has a ContextMenu the item is appended after a separator,
/// preserving any existing items.
/// </summary>
/// <remarks>
/// <para>
/// It copies the text of the cell the menu was asked for over: the one under the pointer, or, from the keyboard, the
/// grid's current one, on which its focus is. Asked for beside the cells, as over a column's header, or from the keyboard
/// while the current cell is scrolled out of sight, it copies nothing.
/// </para>
/// The item's words and its tooltip are the host's, or the defaults of <see cref="WrapperStrings"/>. Its header is a
/// string, as a menu item's is, so a host's words may mark an access key with an underscore; a screen reader reads
/// them without it. Its automation id is its grid's, then <c>#copy-value</c>, and follows it: a window with two such
/// grids gives each an id of its own, since a grid with none gives <c>CopyValue#copy-value</c>. So do the two buttons a
/// theme gives the menu built for a grid that has none, shown while the menu is taller than its window; a menu of the
/// host's keeps its own.
/// </remarks>
public static class CopyValue
{
    /// <summary>What is written when copying a cell's text fails: the family's form, filled by the logger.</summary>
    internal const string CopyFailedLine = "[Editor.CopyFailed] reason={Reason}";

    private static readonly ConditionalWeakTable<DataGrid, LastCellHolder> s_last = new();

    private sealed class LastCellHolder
    {
        public DataGridCell? Cell;
    }

    // ── Attached properties ──────────────────────────────────────────────────

    /// <summary>Identifies the <c>IsEnabled</c> attached property.</summary>
    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<DataGrid, bool>("IsEnabled", typeof(CopyValue));

    // Sentinel that prevents AttachCopyMenuItem from running more than once per DataGrid instance.
    private static readonly AttachedProperty<bool> IsMenuAttachedProperty =
        AvaloniaProperty.RegisterAttached<DataGrid, bool>("IsMenuAttached", typeof(CopyValue));

    static CopyValue()
    {
        IsEnabledProperty.Changed.AddClassHandler<DataGrid>(OnIsEnabledChanged);
    }

    /// <summary>Reads the <c>IsEnabled</c> attached property.</summary>
    /// <param name="dg">The DataGrid to read it from.</param>
    /// <returns>The current value.</returns>
    public static bool GetIsEnabled(DataGrid dg)
    {
        return dg.GetValue(IsEnabledProperty);
    }

    /// <summary>Writes the <c>IsEnabled</c> attached property.</summary>
    /// <param name="dg">The DataGrid to write it on.</param>
    /// <param name="value">The value to set.</param>
    public static void SetIsEnabled(DataGrid dg, bool value)
    {
        dg.SetValue(IsEnabledProperty, value);
    }

    // ── Wiring ───────────────────────────────────────────────────────────────

    private static void OnIsEnabledChanged(DataGrid dg, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.NewValue is not true)
        {
            return;
        }

        // Handled ones too: a menu the host set before this has marked the request it opened for.
        dg.AddHandler(InputElement.ContextRequestedEvent, OnContextRequested,
            RoutingStrategies.Bubble, handledEventsToo: true);

        // Defer ContextMenu modification until the control loads so that any
        // ContextMenu declared in AXAML is already attached.
        dg.Loaded += OnLoaded;
    }

    private static void OnLoaded(object? sender, RoutedEventArgs e)
    {
        if (sender is not DataGrid dg)
        {
            return;
        }

        dg.Loaded -= OnLoaded;
        AttachCopyMenuItem(dg);
    }

    private static void AttachCopyMenuItem(DataGrid dg)
    {
        if (dg.GetValue(IsMenuAttachedProperty))
        {
            return;
        }

        dg.SetValue(IsMenuAttachedProperty, true);

        // Its tooltip and its id at a style's priority, so that what a host sets on the item, or gives it by a style,
        // wins over each and stays.
        MenuItem copyItem = new() { Header = WrapperStrings.LabelCopyValue };
        copyItem.SetValue(ToolTip.TipProperty, WrapperStrings.TipCopyValue, BindingPriority.Style);
        copyItem.Bind(
            AutomationProperties.AutomationIdProperty,
            dg.GetObservable(AutomationProperties.AutomationIdProperty, id => PrefixOf(id) + EditorAutomationIds.CopyValueItem),
            BindingPriority.Style);
        copyItem.Click += OnCopyClick;

        if (dg.ContextMenu is null)
        {
            ContextMenu menu = new() { Classes = { EditorClasses.CopyValueMenu } };
            menu.Bind(EditorAutomationIds.PrefixProperty, dg.GetObservable(AutomationProperties.AutomationIdProperty, PrefixOf));
            dg.ContextMenu = menu;
        }
        else
        {
            dg.ContextMenu.Items.Add(new Separator());
        }

        dg.ContextMenu.Items.Add(copyItem);

        // Async void, as an event handler has to be, so the whole body is guarded: a throw escaping
        // it would reach the dispatcher and end the host's process over a failed copy. Reported
        // through Avalonia's logger, which the host routes to wherever it logs and which takes no
        // exception, so its type alone is said.
        async void OnCopyClick(object? sender, RoutedEventArgs e)
        {
            try
            {
                await CopyCellAsync(dg);
            }
            catch (Exception exception)
            {
                Logger.TryGet(LogEventLevel.Warning, LogArea.Control)?.Log(dg, CopyFailedLine, exception.GetType().Name);
            }
        }
    }

    /// <summary>What the automation ids of what is added to a grid begin with: the grid's, or a constant where it has none.</summary>
    private static string PrefixOf(string? grid) => string.IsNullOrEmpty(grid) ? EditorAutomationIds.CopyValue : grid;

    // ── Which cell the menu is asked for over ────────────────────────────────

    /// <remarks>
    /// Each request says its cell anew, whatever asks: a right click, a finger held down or a key. Learnt from a press of
    /// the right button alone, the keyboard's menu copied the cell last right-clicked, or nothing where none was.
    /// </remarks>
    private static void OnContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        if (sender is DataGrid dg)
        {
            DataGridCell? cell = (e.Source as Visual)?.FindAncestorOfType<DataGridCell>(includeSelf: true)
                                 ?? (e.TryGetPosition(dg, out _) ? null : CurrentCellOf(dg));
            s_last.GetOrCreateValue(dg).Cell = cell is not null && IsInSight(cell, dg) ? cell : null;
        }
    }

    /// <summary>The cell the keyboard is on, or null where that is out of sight, or it is on a group's header.</summary>
    /// <remarks>
    /// By the grid's own mark, since its public API names the current column and not the current row. A row the grid has put
    /// aside, or keeps for the focus inside it, stays marked as it was, though another cell has become the current one since.
    /// </remarks>
    private static DataGridCell? CurrentCellOf(DataGrid dg) =>
        dg.GetVisualDescendants().OfType<DataGridCell>().FirstOrDefault(cell => cell.Classes.Contains(":current") && IsInSight(cell, dg));

    /// <summary>Whether any of <paramref name="cell"/> is shown in <paramref name="dg"/>.</summary>
    /// <remarks>
    /// The grid hides a row it has put aside. It clips to nothing the current cell scrolled off sideways and the row whose
    /// control has the focus, and leaves the first row's cells to its rows' own clip, so being visible is not enough.
    /// </remarks>
    private static bool IsInSight(DataGridCell cell, DataGrid dg)
    {
        if (!cell.IsEffectivelyVisible)
        {
            return false;
        }

        Rect shown = InGrid(cell, new Rect(cell.Bounds.Size));
        foreach (Visual visual in cell.GetSelfAndVisualAncestors().TakeWhile(visual => visual != dg))
        {
            shown = visual.Clip is { } clip ? shown.Intersect(InGrid(visual, clip.Bounds)) : shown;
        }

        return shown is { Width: > 0, Height: > 0 };

        Rect InGrid(Visual from, Rect area) => from.TransformToVisual(dg) is { } transform ? area.TransformToAABB(transform) : default;
    }

    // ── Copy logic ───────────────────────────────────────────────────────────

    private static async Task CopyCellAsync(DataGrid dg)
    {
        if (!s_last.TryGetValue(dg, out LastCellHolder? holder) || holder.Cell is null)
        {
            return;
        }

        string? text = ExtractText(holder.Cell);
        if (text is null)
        {
            return;
        }

        IClipboard? clipboard = TopLevel.GetTopLevel(dg)?.Clipboard;
        if (clipboard is not null)
        {
            await clipboard.SetTextAsync(text);
        }
    }

    private static string? ExtractText(DataGridCell cell)
    {
        // For DataGridTextColumn and DataGridTemplateColumn (incl. TipCell wrappers),
        // the visible text always lives in the first TextBlock descendant.
        TextBlock? tb = cell.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault();
        return tb?.Text ?? cell.Content?.ToString();
    }
}