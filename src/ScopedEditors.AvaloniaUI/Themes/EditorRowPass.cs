using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

/// <summary>
/// One walk of a row in the order it is laid out, which gives each interactive part a theme wrote in it its name, its tooltip
/// and its automation id, where nothing else has (<c>plans/00010</c>, decision 9).
/// </summary>
/// <remarks>
/// <para>
/// <b>An id</b> is that of the nearest control above the part that has one, or else the row's path, and the part's role:
/// <c>settings.name#clear</c>. The parts of one role under one id are numbered together from the second, by the place of the
/// controls that own them, and a control counts whether or not it has the part now, since Fluent's clear button comes and goes
/// with the focus: two boxes with no id give <c>settings.name#clear</c> and <c>settings.name#clear2</c>, the second whether or
/// not the first is there. The part inside an item takes the text the item's header shows as well, <c>#expand:Models</c>, and
/// its number only where two items show the same. With neither an id above it nor a path, a part gets none.
/// </para>
/// <para>
/// What a popup shows is walked after the row itself, so that opening one gives nothing beside it another number. A grid's
/// cells count in the order of its columns, wherever a person drags one.
/// </para>
/// <para>
/// A part an event concerned is given everything anew, and so is one that was not in the pass before, since it is new or was out
/// of view; any other only its id, and only where that has changed. What a pass made for a text box's parts is kept until the
/// next, for a button Fluent puts in the box meanwhile.
/// </para>
/// </remarks>
internal sealed class EditorRowPass(EditorRow row, IReadOnlyDictionary<Control, bool> concerned)
{
    private readonly Dictionary<Control, Owner> _owners = [];
    private readonly Dictionary<Control, Owner> _boxes = [];
    private readonly Dictionary<(string Id, string Role, string Header), int> _counted = [];
    private readonly Queue<(Control Content, string? Id, bool IsConcerned)> _popups = [];

    /// <summary>Walks the row, and returns each text box in it with what is made for the box's parts.</summary>
    internal Dictionary<Control, Owner> Run()
    {
        Visit(row.Root, row.Path, isConcerned: false);
        while (_popups.TryDequeue(out (Control Content, string? Id, bool IsConcerned) popup))
        {
            Visit(popup.Content, popup.Id, popup.IsConcerned);
        }

        return _boxes;
    }

    /// <summary>
    /// Gives <paramref name="button"/>, which has come to a row alone since the row's last pass, what it takes, where Fluent has put
    /// it in one of <paramref name="boxes"/>, which that pass, the one whose number is <paramref name="pass"/>, returned.
    /// </summary>
    /// <remarks>
    /// It counts into that pass, which made all it is given. The next one would else take it for new and give it everything again,
    /// which shuts its tooltip: what a tooltip shows asks for a pass as it opens.
    /// </remarks>
    /// <returns>
    /// Whether it has all it takes, as a button of the host's has. It takes another pass where something between the button and its
    /// box has an id, with which the button's then begins, or where another part of the box has its number.
    /// </returns>
    internal static bool GiveAlone(Button button, IReadOnlyDictionary<Control, Owner> boxes, int pass)
    {
        if (FluentBoxOf(button) is not (var box, var part))
        {
            return true;
        }

        if (!boxes.TryGetValue(box, out Owner? owner) ||
            button.GetVisualAncestors().TakeWhile(above => above != box).Any(static above => above is Control control && IdOf(control) is not null) ||
            !owner.TryTake(part, button, out string? id))
        {
            return false;
        }

        GivenPart given = GivenPart.Of(button);
        given.CountInto(pass);
        given.GiveAll(owner.Kind.Parts[part], box, id);
        return true;
    }

    /// <summary>The automation id <paramref name="control"/> has, or null where it has none or a blank one.</summary>
    private static string? IdOf(Control control) => AutomationProperties.GetAutomationId(control) is { Length: > 0 } id ? id : null;

    /// <param name="control">The control.</param>
    /// <param name="id">The id of the nearest control above it that has one, or the row's path, or null.</param>
    /// <param name="isConcerned">Whether an event concerned all in a control above it.</param>
    private void Visit(Control control, string? id, bool isConcerned)
    {
        // A row inside this one gives its own, and a container a list has dropped is in none.
        if (control.GetValue(EditorParts.RowProperty) != row)
        {
            return;
        }

        bool isMarked = concerned.TryGetValue(control, out bool allInIt);
        isConcerned |= isMarked && allInIt;

        if (control is CalendarDayButton)
        {
            GivenPart day = GivenPart.Of(control);
            if (!day.WasInThePassBefore(row.Passes) || isConcerned)
            {
                day.FollowDate();
            }
        }
        else if (PartOf(control) is var (owner, part) && owner is not null)
        {
            Give(control, owner, part, id, isConcerned);
        }

        id = IdOf(control) ?? id;
        if (control is TemplatedControl templated)
        {
            Count(templated, id, isConcerned || isMarked);
        }

        VisitAllIn(control, id, isConcerned);
    }

    private (Owner? Owner, int Part) PartOf(Control control)
    {
        if (control.TemplatedParent is Control parent && _owners.TryGetValue(parent, out Owner? owner) && owner.Kind.PlaceOf(control) is >= 0 and var part)
        {
            return (owner, part);
        }

        return FluentBoxOf(control) is (var box, var inBox) && _owners.TryGetValue(box, out owner) ? (owner, inBox) : default;
    }

    private void Give(Control control, Owner owner, int part, string? id, bool isConcerned)
    {
        // Its owner's place gives it its number, unless something between the two has an id of its own.
        if (owner.Id != id || !owner.TryTake(part, control, out string? wanted))
        {
            wanted = Next(id, owner.Kind.Parts[part].Role, owner.Header);
        }

        GivenPart given = GivenPart.Of(control);
        if (!given.WasInThePassBefore(row.Passes) || isConcerned || owner.IsConcerned)
        {
            given.GiveAll(owner.Kind.Parts[part], owner.Control, wanted);
        }
        else
        {
            given.RenewId(wanted);
        }
    }

    /// <summary>Counts <paramref name="control"/> for each role its parts have, whether or not it has them now.</summary>
    private void Count(TemplatedControl control, string? id, bool isConcerned)
    {
        // Two controls of Avalonia's own write their parts through another inside them, which counts as them.
        if (control is ButtonSpinner or CalendarItem &&
            control.TemplatedParent is NumericUpDown or Calendar &&
            _owners.TryGetValue((Control)control.TemplatedParent, out Owner? outer))
        {
            _owners[control] = outer;
            return;
        }

        if (EditorPartKind.Of(control) is not { } kind)
        {
            return;
        }

        string? header = null;
        if (kind.TakesHeader && (header = ItemHeader.Read(control)) is null)
        {
            return;
        }

        Owner owner = new(control, kind, id, header, isConcerned);
        for (int i = 0; i < kind.Parts.Length; i++)
        {
            owner.Ids[i] = Next(id, kind.Parts[i].Role, header);
        }

        _owners[control] = owner;
        if (control is TextBox)
        {
            _boxes[control] = owner;
        }
    }

    private string? Next(string? id, string role, string? header)
    {
        if (id is null)
        {
            return null;
        }

        ref int place = ref CollectionsMarshal.GetValueRefOrAddDefault(_counted, (id, role, header ?? string.Empty), out _);
        place++;
        return id + (header is null ? EditorAutomationIds.Numbered(role, place) : EditorAutomationIds.Numbered(role, place, header));
    }

    private void VisitAllIn(Control control, string? id, bool isConcerned)
    {
        foreach (Control content in row.OpenedOn(control))
        {
            _popups.Enqueue((content, id, isConcerned));
        }

        switch (control)
        {
            case Popup popup:
                if (popup.Child is { } shown)
                {
                    _popups.Enqueue((shown, id, isConcerned));
                }

                break;

            // The panel's children are in the order their containers were made, whichever item each shows now. Its own list tells the
            // place of each: a carousel page's pages are items of no list by their parents.
            case VirtualizingPanel { TemplatedParent: ItemsControl list } panel:
                VisitInOrder(panel, container => PlaceOfItem(list, container), id, isConcerned);
                break;

            // A row or a group's header the grid keeps for later is hidden and nowhere.
            case DataGridRowsPresenter rows:
                VisitInOrder(rows, static row => row.IsVisible ? row.Bounds.Y : null, id, isConcerned);
                break;

            default:
                if (control is DataGrid or Panel { TemplatedParent: null, IsItemsHost: false })
                {
                    EditorParts.Hear(control);
                }

                // By index, since a host may change what a control holds as a part in it takes its name.
                IReadOnlyList<Visual> children = control.GetVisualChildren() as IReadOnlyList<Visual> ?? [.. control.GetVisualChildren()];
                for (int i = 0; i < children.Count; i++)
                {
                    if (children[i] is Control inside)
                    {
                        Visit(inside, id, isConcerned);
                    }
                }

                break;
        }
    }

    /// <summary>The place of the item <paramref name="container"/> shows among those of its list, or null where the list keeps it hidden.</summary>
    /// <remarks>
    /// A carousel tells no place of the item that goes while a transition shows both, nor of the one that comes while a person
    /// swipes. Each comes after the one it does, so that this one keeps its ids.
    /// </remarks>
    private static double? PlaceOfItem(ItemsControl list, Control container) =>
        list.IndexFromContainer(container) is >= 0 and var index ? index
        : container.IsVisible ? double.PositiveInfinity
        : null;

    private void VisitInOrder(Panel panel, Func<Control, double?> place, string? id, bool isConcerned)
    {
        foreach ((Control child, _) in panel.Children
                                             .Select(child => (Child: child, Place: place(child)))
                                             .Where(static placed => placed.Place is not null)
                                             .OrderBy(static placed => placed.Place)
                                             .ToList())
        {
            Visit(child, id, isConcerned);
        }
    }

    /// <summary>
    /// The box Fluent has put <paramref name="control"/> in, as its <see cref="TextBox.InnerRightContent"/>, and its place among the
    /// box's parts, or null for any other control, a button the host puts in a box among them.
    /// </summary>
    /// <remarks>
    /// Fluent gives the button no name and no class, so what tells it is the theme it holds, the one instance the box finds
    /// under Fluent's key. A button of the host's that holds that theme, Fluent's used again or one the host declares under the
    /// key, is read as Fluent's (<c>plans/00010</c>, Limits).
    /// </remarks>
    private static (TextBox Box, int Part)? FluentBoxOf(Control control)
    {
        if (control is not Button { Theme: { } theme } || control.FindAncestorOfType<TextBox>() is not { } box || box.InnerRightContent != control)
        {
            return null;
        }

        string? role = control is ToggleButton
            ? ReferenceEquals(theme, ThemeOf(box, FluentTextBoxKeys.RevealButton)) ? EditorAutomationIds.Reveal : null
            : ReferenceEquals(theme, ThemeOf(box, FluentTextBoxKeys.ClearButton)) ? EditorAutomationIds.Clear : null;
        return role is null ? null : (box, EditorPartKind.PlaceInBox(role));
    }

    private static object? ThemeOf(TextBox box, [ResourceKey(typeof(FluentTextBoxKeys))] string key) =>
        box.TryFindResource(key, box.ActualThemeVariant, out object? theme) ? theme : null;

    /// <summary>A control whose parts a theme writes, with the id each of them takes where nothing between them has one.</summary>
    internal sealed class Owner(Control control, EditorPartKind kind, string? id, string? header, bool isConcerned)
    {
        private readonly Control?[] _takers = new Control?[kind.Parts.Length];

        internal Control Control { get; } = control;

        internal EditorPartKind Kind { get; } = kind;

        /// <summary>The id its parts' begin with.</summary>
        internal string? Id { get; } = id;

        /// <summary>The text its header shows, where a part's id holds it.</summary>
        internal string? Header { get; } = header;

        /// <summary>Whether an event concerned its parts.</summary>
        internal bool IsConcerned { get; } = isConcerned;

        /// <summary>The ids made for its kind's parts, one for each.</summary>
        internal string?[] Ids { get; } = new string?[kind.Parts.Length];

        /// <summary>
        /// Gives out the id made for the part at <paramref name="place"/>, to the first control that asks for it and, as often as it
        /// comes again, to no other: whether <paramref name="part"/> is that one.
        /// </summary>
        internal bool TryTake(int place, Control part, out string? id)
        {
            id = Ids[place];
            return (_takers[place] ??= part) == part;
        }
    }
}
