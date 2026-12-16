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
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Behaviors;

/// <summary>
/// Attached behaviour that adds a "Copy value" context-menu item to any DataGrid.
/// Opt-in per DataGrid: <c>behaviors:CopyValue.IsEnabled="True"</c>.
/// If the DataGrid already has a ContextMenu the item is appended after a separator,
/// preserving any existing items.
/// </summary>
/// <remarks>
/// The item's words and its tooltip are the host's, or the defaults of <see cref="WrapperStrings"/>. Its header is a
/// string, as a menu item's is, so a host's words may mark an access key with an underscore; a screen reader reads
/// them without it. Its automation id is its grid's, then <c>#copy-value</c>, and follows it: a window with two such
/// grids gives each an id of its own, since a grid with none gives <c>CopyValue#copy-value</c>.
/// </remarks>
public static class CopyValue
{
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

        dg.AddHandler(InputElement.PointerPressedEvent, OnPointerPressed,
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
            dg.GetObservable(AutomationProperties.AutomationIdProperty, IdOfItem),
            BindingPriority.Style);
        copyItem.Click += OnCopyClick;

        if (dg.ContextMenu is null)
        {
            dg.ContextMenu = new ContextMenu();
        }
        else
        {
            dg.ContextMenu.Items.Add(new Separator());
        }

        dg.ContextMenu.Items.Add(copyItem);

        // Async void, as an event handler has to be, so the whole body is guarded: a throw escaping
        // it would reach the dispatcher and end the host's process over a failed copy. Reported
        // through Avalonia's logger, which the host routes to wherever it logs.
        async void OnCopyClick(object? sender, RoutedEventArgs e)
        {
            try
            {
                await CopyCellAsync(dg);
            }
            catch (Exception ex)
            {
                Logger.TryGet(LogEventLevel.Warning, LogArea.Control)?
                    .Log(dg, "Copying a cell's value to the clipboard failed: {Exception}", ex);
            }
        }
    }

    /// <summary>The automation id of the item added to a grid whose own is <paramref name="grid"/>.</summary>
    private static string IdOfItem(string? grid) =>
        (string.IsNullOrEmpty(grid) ? EditorAutomationIds.CopyValue : grid) + EditorAutomationIds.CopyValueItem;

    // ── Pointer handler ──────────────────────────────────────────────────────

    private static void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not DataGrid dg)
        {
            return;
        }

        if (!e.GetCurrentPoint(null).Properties.IsRightButtonPressed)
        {
            return;
        }

        Visual? source = e.Source as Visual;
        DataGridCell? cell = source is DataGridCell c
            ? c
            : source?.GetVisualAncestors().OfType<DataGridCell>().FirstOrDefault();

        s_last.GetOrCreateValue(dg).Cell = cell;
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