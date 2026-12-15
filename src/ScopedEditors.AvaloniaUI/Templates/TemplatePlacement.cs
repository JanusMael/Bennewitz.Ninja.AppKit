using System.Collections.Specialized;
using System.Runtime.CompilerServices;
using Avalonia.Controls.Templates;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Templates;

/// <summary>
/// The package's four data templates in the list of one application or control: put at its end when the first
/// <c>Themes/Editors.axaml</c> joins that owner's styles, kept last as the list changes, and taken away when the last
/// of them leaves (<c>plans/00010</c>, decisions 2 and 6).
/// </summary>
/// <remarks>
/// <para>
/// Avalonia shows a value through the first template of a list that matches it, so at the end the package's show only
/// what none of the owner's own does, wherever the host declares its own: in its markup before the include or after
/// it, or in code later.
/// </para>
/// <para>
/// ⚠ Whoever subscribes to the list's changes after this does is told of the package's moves before the change that
/// called for them, whose index is then out of date. Nothing in Avalonia subscribes to one
/// (measured 2026-12-11, Avalonia 12.1.3).
/// </para>
/// </remarks>
internal sealed class TemplatePlacement
{
    /// <summary>The placement in each owner's list, kept as long as the owner is.</summary>
    private static readonly ConditionalWeakTable<IDataTemplateHost, TemplatePlacement> Placements = new();

    private readonly DataTemplates _list;

    private readonly IDataTemplate[] _templates =
    [
        new AppSeverityTemplate(),
        new DangerAssessmentTemplate(),
        new BooleanStatusTemplate(),
        new EditorScopeTemplate(),
    ];

    /// <summary>How many includes of <c>Editors.axaml</c> are in the owner's styles.</summary>
    private int _includes;

    /// <summary>Whether a change to the list is this one's own, which it does not answer.</summary>
    private bool _moving;

    private TemplatePlacement(IDataTemplateHost owner)
    {
        _list = owner.DataTemplates;
    }

    /// <summary>Counts one more include in <paramref name="owner"/>'s styles; the first puts the templates in its list.</summary>
    /// <param name="owner">The application or the control.</param>
    internal static void Join(IDataTemplateHost owner)
    {
        TemplatePlacement placement = Placements.GetValue(owner, static joined => new TemplatePlacement(joined));
        placement._includes++;
        if (placement._includes == 1)
        {
            placement._list.CollectionChanged += placement.OnListChanged;
            placement.KeepLast();
        }
    }

    /// <summary>Counts one include fewer in <paramref name="owner"/>'s styles; the last takes the templates away.</summary>
    /// <param name="owner">The application or the control, which an include joined.</param>
    internal static void Leave(IDataTemplateHost owner)
    {
        if (!Placements.TryGetValue(owner, out TemplatePlacement? placement))
        {
            return;
        }

        placement._includes--;
        if (placement._includes == 0)
        {
            placement._list.CollectionChanged -= placement.OnListChanged;
            placement.TakeOut();
        }
    }

    private void OnListChanged(object? sender, NotifyCollectionChangedEventArgs change)
    {
        if (!_moving)
        {
            KeepLast();
        }
    }

    /// <summary>Puts the templates at the end of the list, unless they are there already.</summary>
    private void KeepLast()
    {
        if (_list.TakeLast(_templates.Length).SequenceEqual(_templates))
        {
            return;
        }

        _moving = true;
        try
        {
            TakeOut();
            _list.AddRange(_templates);
        }
        finally
        {
            _moving = false;
        }
    }

    private void TakeOut()
    {
        foreach (IDataTemplate template in _templates)
        {
            _list.Remove(template);
        }
    }
}
