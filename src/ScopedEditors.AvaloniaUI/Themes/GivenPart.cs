using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Diagnostics;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Converters;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

/// <summary>
/// What the package has given one part a theme wrote: its name, its tooltip and its automation id (<c>plans/00010</c>,
/// decision 9).
/// </summary>
/// <remarks>
/// <para>
/// Each is given only where nothing else has set it, as <c>GetDiagnostic</c> reports, and at
/// <see cref="BindingPriority.Style"/>, so that what a host sets stays the host's, a style it adds later among them, and what
/// a theme's template or a control's own code sets stays theirs. A control theme that a host gives the part or its control
/// later is the one exception, until the part is given all anew: a theme's values rank below every style's.
/// </para>
/// <para>
/// A value set from code at that priority is told from a style's by nothing but what setting it returned, which is kept here
/// and takes it back: <c>ClearValue</c> leaves it where it is.
/// </para>
/// <para>
/// A binding in a style or a theme counts as set before it has a value, the property's default until then (Avalonia 12.1.3,
/// <c>UntypedBindingExpressionBase.cs</c>, 172 to 182), so the package gives nothing there and the binding's value shows as it
/// arrives. Nor does it where a host sets a tooltip of null, which says that the part has none.
/// </para>
/// <para>
/// ⚠ <b>The tooltip of a control is never copied to the part that stands for it.</b> Avalonia finds the control's own over the
/// part, where and when the host has it open, and the host's handlers hear it, which they would not of a copy; and one that is
/// a control can be in one popup alone. The part is read with the control's help text or, where that is blank, with what its
/// tooltip says, as a screen reader would read the control, since the part has the focus and the control has not. While the part
/// has an error it is read with neither: a peer reads a help text before an error, and so would never read the error.
/// </para>
/// </remarks>
internal sealed class GivenPart
{
    private static readonly AttachedProperty<GivenPart?> GivenProperty =
        AvaloniaProperty.RegisterAttached<Control, GivenPart?>("Given", typeof(GivenPart));

    /// <summary>Whether the id that changes now is one the package gives, which is no news to the row's pass.</summary>
    [ThreadStatic]
    private static bool _givingId;

    private readonly Control _part;
    private EditorPart? _kind;
    private IDisposable? _name;
    private IDisposable? _tip;
    private IDisposable? _placement;
    private IDisposable? _offset;
    private IDisposable? _help;
    private IDisposable? _id;
    private string? _wantedId;
    private int _pass;

    private GivenPart(Control part) => _part = part;

    /// <summary>Whether the id that changes now is one the package gives.</summary>
    internal static bool IsGivingId => _givingId;

    /// <summary>Whether a row's pass has given the part what it takes there.</summary>
    internal bool IsInRow { get; private set; }

    /// <summary>What <paramref name="part"/> has been given, made as it is first asked for.</summary>
    internal static GivenPart Of(Control part)
    {
        if (part.GetValue(GivenProperty) is not { } given)
        {
            given = new GivenPart(part);
            part.SetValue(GivenProperty, given);
        }

        return given;
    }

    /// <summary>What <paramref name="part"/> has been given, or null where it has been given nothing.</summary>
    internal static GivenPart? Find(Control part) => part.GetValue(GivenProperty);

    /// <summary>
    /// Counts the part into the pass of its row whose number is <paramref name="pass"/>, and tells whether it was in the one before,
    /// so that it misses nothing but what has been asked for since.
    /// </summary>
    /// <remarks>
    /// One that has come to the row since was not, nor was one in what a tab or a page holds while another was shown: whatever that
    /// pass gave anew, this one has missed.
    /// </remarks>
    internal bool WasInThePassBefore(int pass)
    {
        bool was = IsInRow && _pass == pass - 1;
        CountInto(pass);
        return was;
    }

    /// <summary>Counts the part into the pass of its row whose number is <paramref name="pass"/>.</summary>
    internal void CountInto(int pass) => _pass = pass;

    /// <summary>
    /// Gives the part its name as <paramref name="kind"/> has it, the name of <paramref name="control"/>, whose part it is, where
    /// it stands for it. One given before is taken back first.
    /// </summary>
    internal void GiveName(EditorPart kind, Control control)
    {
        TakeBack(ref _name);
        _kind = kind;
        if (kind.StandsForControl)
        {
            _name = Follow(AutomationProperties.NameProperty, control.GetObservable(AutomationProperties.NameProperty));
        }
        else if (kind.Name is { } word)
        {
            _name = Give(AutomationProperties.NameProperty, word);
        }
    }

    /// <summary>Takes the part's name back, as another template takes its control's over.</summary>
    internal void TakeNameBack() => TakeBack(ref _name);

    /// <summary>Gives the part all it takes in a row, and takes back first what it was given there before.</summary>
    internal void GiveAll(EditorPart kind, Control control, string? id)
    {
        // A name the part has wherever it is was given already, as its control's template was applied.
        if (IsInRow || _name is null)
        {
            GiveName(kind, control);
        }

        TakeTipBack();
        _kind = kind;
        if (kind.StandsForControl)
        {
            _help = FollowHelp(control);
        }
        else if (kind.Tip is { } word)
        {
            GiveTip(word);
        }

        IsInRow = true;
        GiveId(id);
    }

    /// <summary>
    /// Gives a calendar's day button the date it holds as its data for a name, in the current culture's long form: what it
    /// shows is the day's number alone, and the calendar gives it another date in place as it shows another month.
    /// </summary>
    internal void FollowDate()
    {
        TakeBack(ref _name);
        IsInRow = true;
        _name = Follow(
            AutomationProperties.NameProperty,
            _part.GetObservable(StyledElement.DataContextProperty, static date => (date as DateTime?)?.ToString("D", CultureInfo.CurrentCulture)));
    }

    /// <summary>Gives the part <paramref name="id"/> where it is not the one given last, or where that one was not the part's.</summary>
    internal void RenewId(string? id)
    {
        if (_id is null || !string.Equals(id, _wantedId, StringComparison.Ordinal))
        {
            GiveId(id);
        }
    }

    /// <summary>
    /// Takes back what the part was given in a row, as it leaves it. A name it has wherever it is stays: a control put
    /// elsewhere applies no template again.
    /// </summary>
    internal void LeaveRow()
    {
        if (!IsInRow)
        {
            return;
        }

        IsInRow = false;
        GiveId(null);
        TakeTipBack();
        if (_kind is not { NamedEverywhere: true })
        {
            TakeBack(ref _name);
        }
    }

    private static void TakeBack(ref IDisposable? given)
    {
        given?.Dispose();
        given = null;
    }

    /// <remarks>
    /// A list's opens at its edge. At the pointer, where Avalonia opens one, it would lie over the next item, stay there as the
    /// pointer moves down, and take the press meant for that one.
    /// </remarks>
    private void GiveTip(Func<string> word)
    {
        _tip = Give(ToolTip.TipProperty, word);
        if (_tip is not null && _part is ListBox)
        {
            _placement = Set(ToolTip.PlacementProperty, PlacementMode.Bottom);
            _offset = Set(ToolTip.VerticalOffsetProperty, 0);
        }
    }

    /// <summary>Takes back the part's tooltip, where it opens, and what the part is read with in place of one.</summary>
    private void TakeTipBack()
    {
        TakeBack(ref _tip);
        TakeBack(ref _placement);
        TakeBack(ref _offset);
        TakeBack(ref _help);
    }

    private void GiveId(string? id)
    {
        _wantedId = id;
        bool giving = _givingId;
        _givingId = true;
        try
        {
            TakeBack(ref _id);
            if (id is not null && IsUnset(AutomationProperties.AutomationIdProperty))
            {
                _id = _part.SetValue(AutomationProperties.AutomationIdProperty, id, BindingPriority.Style);
            }
        }
        finally
        {
            _givingId = giving;
        }
    }

    private IDisposable? Give<T>(StyledProperty<T?> property, Func<T> word)
        where T : class =>
        IsUnset(property) ? _part.SetValue(property, word(), BindingPriority.Style) : null;

    private IDisposable? Set<T>(StyledProperty<T> property, T value)
        where T : struct =>
        IsUnset(property) ? _part.SetValue(property, value, BindingPriority.Style) : null;

    private IDisposable? Follow<T>(StyledProperty<T?> property, IObservable<T?> source)
        where T : class =>
        IsUnset(property) ? _part.Bind(property, source, BindingPriority.Style) : null;

    private IDisposable? FollowHelp(Control control) =>
        IsUnset(AutomationProperties.HelpTextProperty)
            ? _part.Bind(AutomationProperties.HelpTextProperty, new MultiBinding
            {
                Bindings =
                [
                    _part[!DataValidationErrors.HasErrorsProperty], control[!AutomationProperties.HelpTextProperty], control[!ToolTip.TipProperty],
                ],
                Converter = new TextUnlessInError(),
                Priority = BindingPriority.Style,
            })
            : null;

    /// <remarks>A value <c>SetCurrentValue</c> gave a property nothing had set is reported unset, and is somebody's.</remarks>
    private bool IsUnset(AvaloniaProperty property) =>
        !_part.IsSet(property) ||
        _part.GetDiagnostic(property) is { Priority: BindingPriority.Unset, IsOverriddenCurrentValue: false };

    /// <summary>The first text among values the first of which says whether there is an error, and none while there is one.</summary>
    private sealed class TextUnlessInError : IMultiValueConverter
    {
        private readonly FirstNonBlankConverter _text = new();

        public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture) =>
            values[0] is true ? null : _text.Convert(values, targetType, parameter, culture);
    }
}
