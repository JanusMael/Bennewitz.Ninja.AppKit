using System.Collections.ObjectModel;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.ViewModels;

/// <summary>
/// Editor for string-array properties — shows a list with Add/Remove controls.
/// Mixed-type arrays: non-string elements are coerced to their string representation.
/// </summary>
public partial class StringArrayPropertyEditorViewModel : PropertyEditorViewModel
{
    /// <summary>Create an editor for <paramref name="schema"/> that writes to
    /// <paramref name="editingScope"/>.</summary>
    /// <param name="schema">Describes the property being edited.</param>
    /// <param name="editingScope">The scope edits are written to.</param>
    public StringArrayPropertyEditorViewModel(IEditorSchema schema, IEditorScope editingScope)
        : base(schema, editingScope)
    {
        Items = [];
        Items.CollectionChanged += (_, _) =>
        {
            // Routed through the shared TrackValueSet helper.
            TrackValueSet(Items.Count > 0);
            OnPropertyChanged(nameof(IsValueSet));
        };
    }

    /// <summary>The editable items. Mutating this collection is what makes the value set.</summary>
    public ObservableCollection<string> Items { get; }

    /// <summary>True when this editor holds a value of its own (the collection is non-empty) rather than
    /// inheriting one from a broader scope.</summary>
    public bool IsValueSet => Items.Count > 0;

    /// <summary>
    /// Watermark for the "add item" text box — shows the first example value from the schema
    /// if any examples are defined, otherwise falls back to a generic "Add item…" prompt, each
    /// the host's words through <see cref="WrapperStrings.LabelExample"/> and
    /// <see cref="WrapperStrings.LabelAddItemPrompt"/>.
    /// </summary>
    public string AddItemWatermark =>
        Schema.Examples.Count > 0
            ? WrapperStrings.LabelExampleFor(Schema.Examples[0])
            : WrapperStrings.LabelAddItemPrompt;

    [ObservableProperty] private string _newItemText = string.Empty;

    [RelayCommand(CanExecute = nameof(CanAddItem))]
    private void AddItem()
    {
        string text = NewItemText.Trim();
        if (string.IsNullOrEmpty(text) || Items.Contains(text))
        {
            return;
        }

        Items.Add(text);
        NewItemText = string.Empty;
    }

    private bool CanAddItem()
    {
        return !string.IsNullOrWhiteSpace(NewItemText);
    }

    /// <summary>Takes out the first item equal to <paramref name="item"/>, whichever of several the person meant.</summary>
    [RelayCommand]
    private void RemoveItem(string item)
    {
        Items.Remove(item);
    }

    /// <summary>Takes out the item at <paramref name="index"/>, and nothing where the list holds none there.</summary>
    [RelayCommand]
    private void RemoveItemAt(int index)
    {
        if (index >= 0 && index < Items.Count)
        {
            Items.RemoveAt(index);
        }
    }

    partial void OnNewItemTextChanged(string value)
    {
        AddItemCommand.NotifyCanExecuteChanged();
    }

    /// <inheritdoc/>
    public override object? ToValue()
    {
        if (Items.Count == 0)
        {
            return null;
        }

        return Items.Select(s => (object?)s).ToList();
    }

    /// <inheritdoc/>
    public override void LoadFromValue(IEditorValue value, IEditorScope editingScope)
    {
        EditingScope = editingScope;
        EffectiveScope = value.EffectiveScope;
        IsOverridden = value.IsOverridden;

        Items.Clear();
        object? scopeValue = value.GetValueAt(editingScope);
        if (scopeValue is IReadOnlyList<object?> list)
        {
            foreach (object? item in list)
            {
                string? s = item as string ?? item?.ToString();
                if (s != null)
                {
                    Items.Add(s);
                }
            }
        }

        IsModified = Items.Count > 0;
        UpdateOtherScopesWithData(value, editingScope);
        UpdateInheritedDisplay(value, editingScope);
    }

    /// <inheritdoc/>
    protected override void OnResetToInherited()
    {
        Items.Clear();
    }
}