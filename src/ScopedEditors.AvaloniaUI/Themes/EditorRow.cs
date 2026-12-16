using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.ViewModels;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

/// <summary>
/// A property's row as <see cref="EditorParts"/> sees it: the control marked, what in it an event concerned since the last
/// <see cref="EditorRowPass"/>, and the one pass that answers all of them (<c>plans/00010</c>, decision 9).
/// </summary>
internal sealed class EditorRow
{
    private readonly Control _root;
    private Dictionary<Control, bool> _concerned = [];
    private Dictionary<Control, List<Popup>>? _opened;
    private Dictionary<Control, EditorRowPass.Owner> _boxes = [];
    private bool _isPosted;
    private bool _isWaiting;

    internal EditorRow(Control root)
    {
        _root = root;
        root.DataContextChanged += OnDataContextChanged;
        root.AttachedToVisualTree += OnAttachedToVisualTree;
    }

    /// <summary>The control marked a row.</summary>
    internal Control Root => _root;

    /// <summary>The path of the property the row shows, or null where its data is no property editor's, or has none.</summary>
    internal string? Path => _root.DataContext is PropertyEditorViewModel { Path: { Length: > 0 } path } ? path : null;

    /// <summary>How many passes the row has had, the one that runs now among them.</summary>
    internal int Passes { get; private set; }

    /// <summary>Asks for a pass that gives what is new in the row, and each id the row's order now gives another number.</summary>
    /// <remarks>
    /// Posted to run once what is being laid out has been, so that each part has its styles, each header its text and each grid's
    /// row its place.
    /// </remarks>
    internal void Schedule()
    {
        if (!_isPosted)
        {
            _isPosted = true;
            _root.Dispatcher.Post(Run, DispatcherPriority.Loaded);
        }
    }

    /// <summary>
    /// Asks for a pass that takes back what the parts of <paramref name="control"/> were given and gives it again: its own parts
    /// alone, or every part in it.
    /// </summary>
    internal void Concern(Control control, bool allInIt)
    {
        _concerned[control] = allInIt || (_concerned.TryGetValue(control, out bool all) && all);
        Schedule();
    }

    /// <summary>Keeps <paramref name="popup"/>, which is in no visual tree, beside the control it opened on.</summary>
    internal void Remember(Popup popup, Control target)
    {
        _opened ??= [];
        if (!_opened.TryGetValue(target, out List<Popup>? popups))
        {
            _opened[target] = popups = [];
        }

        if (!popups.Contains(popup))
        {
            popups.Add(popup);
        }
    }

    /// <summary>What the flyouts and the context menus opened on <paramref name="target"/> hold.</summary>
    internal IEnumerable<Control> OpenedOn(Control target) =>
        _opened is not null && _opened.TryGetValue(target, out List<Popup>? popups)
            ? popups.Select(static popup => popup.Child).OfType<Control>()
            : [];

    /// <summary>
    /// Asks for a pass where <paramref name="control"/>, which has come to the row, has parts, is one its control's template wrote,
    /// or may be what a header shows.
    /// </summary>
    /// <remarks>
    /// What else comes or goes changes nothing a pass gives, such as the icon a box's clear button shows first as the box takes the
    /// focus, and a pass walks the whole row. So the button Fluent puts in a box each time the box takes the focus, whose number
    /// the last pass counted, asks for none.
    /// </remarks>
    internal void Welcome(Control control)
    {
        if (MayChangeAPass(control))
        {
            Schedule();
        }
        else if (control is Button button && !_isPosted)
        {
            _root.Dispatcher.Post(() => GiveAlone(button), DispatcherPriority.Loaded);
        }
    }

    /// <summary>
    /// Holds <paramref name="control"/> no longer, which has left the row, and asks for a pass where the others are numbered
    /// without it, or a header may show something else. A part leaves its control its number.
    /// </summary>
    internal void Forget(Control control)
    {
        _concerned.Remove(control);
        _opened?.Remove(control);
        _boxes.Remove(control);
        if (control is TextBlock || EditorPartKind.HasParts(control))
        {
            Schedule();
        }
    }

    /// <summary>
    /// Asks for a pass as <paramref name="control"/>, which is in the row throughout, is shown again or no more, where anything in it
    /// may change what a pass gives: what comes after it is numbered with it or without it, and it has missed each pass meanwhile.
    /// </summary>
    internal void Turn(Control control)
    {
        if (!_isPosted && control != _root && control.GetSelfAndVisualDescendants().OfType<Control>().Any(MayChangeAPass))
        {
            Schedule();
        }
    }

    /// <summary>Is no row any more, where <paramref name="control"/> is the one marked.</summary>
    internal void End(Control control)
    {
        if (control == _root)
        {
            _root.DataContextChanged -= OnDataContextChanged;
            _root.AttachedToVisualTree -= OnAttachedToVisualTree;
        }
    }

    /// <summary>Whether <paramref name="control"/> has parts, is one its control's template wrote, or may be what a header shows.</summary>
    private static bool MayChangeAPass(Control control) =>
        control is TextBlock || EditorPartKind.HasParts(control) || EditorPartKind.IsPart(control);

    /// <summary>
    /// Gives <paramref name="button"/> what the last pass made for it, where Fluent has put it in a box, and asks for a pass where
    /// that one cannot tell what it takes.
    /// </summary>
    private void GiveAlone(Button button)
    {
        // A pass asked for since gives it all, and another number where its box has another place. Out of a window only a pass waits
        // for one.
        if (!_isPosted && !(_root.IsAttachedToVisualTree() && EditorRowPass.GiveAlone(button, _boxes, Passes)))
        {
            Schedule();
        }
    }

    private void OnDataContextChanged(object? sender, EventArgs e) => Concern(_root, allInIt: true);

    private void OnAttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (_isWaiting)
        {
            _isWaiting = false;
            Schedule();
        }
    }

    private void Run()
    {
        _isPosted = false;
        if (_root.GetValue(EditorParts.RowProperty) != this)
        {
            return;
        }

        ForgetClosed();

        // Out of a window a theme's own keys resolve to nothing, and nothing is laid out. Put back, a row raises nothing in it.
        if (!_root.IsAttachedToVisualTree())
        {
            _isWaiting = true;
            return;
        }

        Dictionary<Control, bool> concerned = _concerned;
        _concerned = [];
        Passes++;
        _boxes = new EditorRowPass(this, concerned).Run();
    }

    /// <summary>Holds no longer what a flyout closed since showed, whether or not the row is in a window that a pass can walk.</summary>
    /// <remarks>
    /// Closed, a flyout is on no control, or on another, and a host may make one for each opening. A control's own context menu stays
    /// on it, closed or open.
    /// </remarks>
    private void ForgetClosed()
    {
        foreach ((Control target, List<Popup> popups) in _opened ?? [])
        {
            popups.RemoveAll(popup => popup.Parent != target);
        }
    }
}
