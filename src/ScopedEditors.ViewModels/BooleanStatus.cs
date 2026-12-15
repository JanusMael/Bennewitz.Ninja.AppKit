namespace Bennewitz.Ninja.ScopedEditors.ViewModels;

/// <summary>
/// The state of a boolean setting's editor, which <see cref="BooleanPropertyEditorViewModel.Status"/> gives from its
/// tri-state value and the property row shows as a word beside the checkbox.
/// </summary>
/// <remarks>
/// A type of its own, and not the <c>bool?</c> it comes from: the Avalonia package shows it through a data template,
/// and a template for <c>bool?</c> in an application would show every boolean any host presents as content
/// (<c>plans/00010</c>, decision 6).
/// </remarks>
public enum BooleanStatus
{
    /// <summary>The editor holds no value of its own, <c>null</c>, and inherits one from a broader scope.</summary>
    Unset,

    /// <summary>The value is <c>true</c>.</summary>
    Enabled,

    /// <summary>The value is <c>false</c>.</summary>
    Disabled,
}
