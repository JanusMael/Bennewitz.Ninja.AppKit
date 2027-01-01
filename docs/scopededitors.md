# Bennewitz.Ninja.ScopedEditors

Schema-driven property editors for structured data whose values can be set at more than one scope,
where one scope overrides another. The model records which scope each value came from and annotates
it with a severity; the view-models present it without referencing any UI framework; the Avalonia
package draws it.

| Package | What it is |
|---|---|
| `Bennewitz.Ninja.ScopedEditors.Abstractions` | The scope and override model: editor schemas, scopes, values, workspaces, the severity model that annotates them, and the contract by which the environment variables a description names become links. Framework-free. |
| `Bennewitz.Ninja.ScopedEditors.ViewModels` | Presentation logic with no UI-framework reference at all, so an editor can be built off the UI thread, and every word the family shows. |
| `Bennewitz.Ninja.ScopedEditors.Avalonia` | Avalonia views, converters and behaviours, a palette for Light and for Dark, data templates by which any control shows a severity, a danger, a status or a scope, two bundled monospace fonts, and an opt-in Semi.Avalonia theme bundle. |

## Install

```bash
dotnet add package Bennewitz.Ninja.ScopedEditors.Avalonia
```

That brings the other two with it. Reference `.Abstractions` or `.ViewModels` on their own from code
that must not see a UI framework.

⚠ `Bennewitz.Ninja.ScopedEditors.Avalonia` depends on Semi.Avalonia and Semi.Avalonia.DataGrid whether or
not you use the Semi theme. It is the only package in the family that does.

It needs Avalonia 12.1.3 and Semi.Avalonia 12.1.0, or later versions of either. This version was also tested
on Avalonia 12.2.2 with Semi.Avalonia 12.2.0.

## Using the Avalonia package

Everything is reached by `avares://` URIs, and an `avares://` URI names the **assembly**.

⚠ **The package and the assembly inside it are named differently.** The package is
`Bennewitz.Ninja.ScopedEditors.Avalonia`; the assembly is `ScopedEditors.AvaloniaUI`, and so are the
namespaces, `Bennewitz.Ninja.ScopedEditors.AvaloniaUI.*`. A URI written from the package name,
`avares://ScopedEditors.Avalonia/…`, names an assembly the package no longer contains.

**With Semi.Avalonia**, merge the one bundle. It carries Semi's theme, its `DataGrid`'s, and
`Editors.axaml`, which is everything the editors need beyond a theme:

```xml
<Application.Styles>
    <StyleInclude Source="avares://ScopedEditors.AvaloniaUI/Themes/SemiBundle.axaml" />
</Application.Styles>
```

**With any other theme**, include `Editors.axaml` alone, after the theme:

```xml
<Application.Styles>
    <FluentTheme />
    <StyleInclude Source="avares://ScopedEditors.AvaloniaUI/Themes/Editors.axaml" />
</Application.Styles>
```

It includes three files and adds two things of its own:

| What it brings | From | Without it |
|---|---|---|
| The colours, under "Colours" | `EditorColors.axaml` | Nothing the package shows has a colour of its own |
| The look of a description's links, and the words and ids of the parts a theme writes in the package's rows and controls | `EditorControls.axaml` | A link looks like the theme's button, and those parts have what the theme gives them |
| The names of six parts a theme leaves unnamed, under "Six names, everywhere" | `AccessibilityNames.axaml` | Until the first row is built, a number box's two buttons are read by the type of their icon |
| The data templates, under "Templates" | `Editors.axaml` itself | A severity, a danger, a status or a scope shows as its value's own text |
| A Warning for a word of yours that fails, under "Words" | `Editors.axaml` itself | That word shows its default, and nothing says so |

A window or a control may include it in its own `Styles` instead. The colours and the templates are then
its own, and the templates join its `DataTemplates`, so they are found before any your application
declares: declare yours in that window or control, or nearer the value. The names that
`AccessibilityNames.axaml` gives reach every window of the application all the same.

The examples below name the package's namespaces so:

```xml
<Window xmlns:behaviors="using:Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Behaviors"
        xmlns:controls="using:Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls"
        xmlns:templates="using:Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Templates"
        xmlns:themes="using:Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes"
        xmlns:vm="using:Bennewitz.Ninja.ScopedEditors.ViewModels" ...>
```

**Fonts.** Two families are bundled, so monospaced text draws the same face on every platform:

| Family | URI | Weights |
|---|---|---|
| JetBrains Mono NL | `avares://ScopedEditors.AvaloniaUI/Assets/Fonts#JetBrains Mono NL` | 400, 600, 700 |
| JetBrains Mono | `avares://ScopedEditors.AvaloniaUI/Assets/Fonts#JetBrains Mono` | 400, 700 |

Prefer NL, the no-ligature cut, wherever the text is literal — a path, a command, a config value. A
ligature draws `!=` or `->` as one glyph, so what the user reads stops matching the file. Ask only for
the weights listed: any other resolves silently to the nearest one. Both families are OFL 1.1, and the
licence travels in the assembly beside them.

## Showing a property

A property's row is a `PropertyEditorWrapper` whose data is a `PropertyEditorViewModel`. A factory makes one
for each of your schemas, and your code loads what it edits and saves it:

```csharp
CompositePropertyEditorFactory factory = new();
factory.Register(
    schema => schema.Name == "hooks",
    (schema, workspace, scope, context) => new HooksEditorViewModel(schema, scope));

IReadOnlyList<PropertyEditorViewModel> editors = factory.CreateForGroup(schemas, workspace, scope);
foreach (PropertyEditorViewModel editor in editors)
{
    editor.LoadFromValue(workspace.GetValue(editor.Path), scope);
    editor.PropertyChanged += (_, change) =>
    {
        if (change.PropertyName != nameof(PropertyEditorViewModel.IsModified))
        {
            return;
        }

        if (editor.IsModified)
        {
            workspace.SetValue(editor.Path, editor.ToValue(), scope);
        }
        else
        {
            workspace.RemoveValue(editor.Path, scope);
        }
    };
}
```

```xml
<ItemsControl ItemsSource="{Binding Editors}">
  <ItemsControl.ItemTemplate>
    <DataTemplate x:DataType="vm:PropertyEditorViewModel">
      <controls:PropertyEditorWrapper />
    </DataTemplate>
  </ItemsControl.ItemTemplate>
</ItemsControl>
```

`schemas`, `workspace` and `scope` are yours, through `IEditorSchema`, `IEditorWorkspace` and `IEditorScope`.
`IsModified` is raised at every change of the value, and not only at the first.

**An editor of your own** is a view model that you register, as `HooksEditorViewModel` is above, and a view
that a template in the application's `DataTemplates` gives it:

```xml
<Application.DataTemplates>
  <DataTemplate DataType="local:HooksEditorViewModel">
    <local:HooksEditorView />
  </DataTemplate>
</Application.DataTemplates>
```

A schema that nothing you register matches takes the package's editor for its `ValueType`.

An editor may offer an action beside its property's name, as a jump to another view of the same value: give
its view model a `HeaderActionText` and a `HeaderActionCommand`, and the row shows a link there while it has
both. The link is disabled while the command cannot run.

⚠ **`Dictionary`, `Complex` and `Unknown` have no editor of the package's,** so such a value gets a text box.
The box is empty where the value is a map or a list, and what is typed into it is saved in that value's place.
The row warns of it with a ⚠ after the property's name, whose tooltip is the view model's
`UnsupportedShapeNotice`. Register an editor for these values and the box and the warning are gone.

**Three more controls** serve a view beside its rows:

```xml
<DataGrid behaviors:CopyValue.IsEnabled="True" AutomationProperties.AutomationId="variables" ... />

<controls:JsonHighlightBlock Json="{Binding Json}" AutomationProperties.AutomationId="preview" />

<controls:TipCell Tip="{Binding Description}">
  <TextBlock Text="{Binding Name}" />
</controls:TipCell>
```

`CopyValue` adds an item to a grid's context menu that copies the text of the cell the menu was opened over
or, from the keyboard, of the grid's current cell, unless that is scrolled out of sight.
`JsonHighlightBlock` shows a JSON text highlighted, which a person can select and copy. `TipCell`, in the
template of a grid's cell, shows its tooltip over the whole cell and not over its text alone.

## Colours

Every colour the package shows comes from a key it declares for Light and for Dark, and what is on
screen follows a change of theme. `EditorColors`, in the `Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes`
namespace, holds each key as a constant:

| Key | What it paints | Light | Dark |
|---|---|---|---|
| `LE.LinkBrush` | A link | `#006B8A` | `#008AB2` |
| `LE.VisitedBrush` | A link that has been opened | `#6B3FA0` | `#956DC5` |
| `LE.EnvVarBrush` | An environment variable's name | `#1565C0` | `#237FE7` |
| `LE.BoolEnabled` | The word of a value that is on | `#2E7D32` | `#35913A` |
| `LE.BoolDisabled` | The word of one that is off | `#C62828` | `#DB4F4F` |
| `LE.BoolUnset` | The word of one that is neither | `#767676` | `#9E9E9E` |
| `AppSeverityCriticalBrush` | A critical setting's glyph, its banner's outline and tint, and text of yours given the severity | `#A8071A` | `#F99090` |
| `AppSeverityCautionBrush` | The same, for a severity that calls for caution | `#874400` | `#F0A03A` |
| `AppSeverityInfoBrush` | The same, for an informational one | `#0050B3` | `#6BB1F2` |
| `AppSeverityNeutralBrush` | The same, for a neutral one | `#666666` | `#AAAAAA` |
| `AppPropertyHeadingBrush` | A property's name | `#1E5573` | `#74C2DE` |
| `AppPropertyHeadingBackgroundBrush` | The fill behind it | `#B8DCE2` | `#1B3A45` |
| `LE.SecondaryTextBrush` | A description, an inherited value and the word that says a value is overridden | `#99000000` | `#99FFFFFF` |
| `LE.RowDividerBrush` | The line below a row | `#33000000` | `#33FFFFFF` |
| `LE.AccentBrush` | A new setting's badge, its word | `#0F4C81` | `#9BCFF2` |
| `LE.AccentBackgroundBrush` | The badge's fill | `#DCEAF7` | `#152C42` |
| `LE.ScopeBadgeBrush` | A scope's badge, its fill | `#767676` | `#767676` |
| `LE.ScopeBadgeTextBrush` | The badge's label | `#FFFFFF` | `#FFFFFF` |
| `LE.JsonKeyBrush` | A key in highlighted JSON | `#0070C0` | `#569CD6` |
| `LE.JsonStringBrush` | A string in it | `#A31515` | `#CE9178` |
| `LE.JsonNumberBrush` | A number in it | `#098658` | `#B5CEA8` |
| `LE.JsonKeywordBrush` | `true`, `false` and `null` in it | `#7B00D4` | `#C586C0` |
| `LE.DangerText` | Nothing of the package's: a warning text of yours | `#C62828` | `#DB4F4F` |
| `LE.DangerBorder` | Nothing of the package's: the border of a warning banner of yours | `#C62828` | `#C62828` |

On the window of Semi's and of Fluent's theme, in Light and in Dark, a colour that paints text reads at
4.5:1 or more, a glyph or a border at 3:1 or more, and the line below a row at 1.5:1 or more. The text of a
badge is measured on the badge's fill, not on the window, where it may not be readable. A theme variant that
inherits neither Light nor Dark takes the Light values.

A host overrides a key by declaring it in `Application.Resources`, in its theme dictionaries for a colour
of each theme:

```xml
<Application.Resources>
  <ResourceDictionary>
    <ResourceDictionary.ThemeDictionaries>
      <ResourceDictionary x:Key="Light">
        <SolidColorBrush x:Key="AppSeverityCautionBrush" Color="#7A4100" />
      </ResourceDictionary>
      <ResourceDictionary x:Key="Dark">
        <SolidColorBrush x:Key="AppSeverityCautionBrush" Color="#FFC46B" />
      </ResourceDictionary>
    </ResourceDictionary.ThemeDictionaries>
  </ResourceDictionary>
</Application.Resources>
```

⚠ A danger's banner lays its severity's colour behind its text at the opacity
`DangerAssessmentTemplate.TintAlpha`, 0.10, under an outline and a glyph of the same colour. The
package's colours leave the outline and the glyph at 3:1 on that tint, and the text at 4.5:1. A lighter
colour leaves less, so a host that declares one checks its own contrast at that opacity.

**An environment variable's name in a view of your own** takes `LE.EnvVarBrush` through a converter the
palette declares:

```xml
<TextBlock Text="{Binding Name}"
           Foreground="{Binding Name, Converter={StaticResource LE.EnvVarNameToBrush}}" />
```

A name bound so follows the application's theme. In a window that requests a theme of its own, give the
text the style class `EnvVar` instead, or declare an `EnvVarNameToBrushConverter` in that window's
resources and give it a `Brush`. An instance with no brush gives no colour, and a `Brush` that is no
solid colour keeps the theme it was given in.

## Style classes

Each control the package ships, and each part it shows, carries a style class, a constant of
`EditorClasses`, by which a host's style selects it. `PropertyEditor` is the row itself, so
`.PropertyEditor Button.ResetButton` is a row's reset button and nothing else:

```xml
<Application.Styles>
  <StyleInclude Source="avares://ScopedEditors.AvaloniaUI/Themes/SemiBundle.axaml" />

  <Style Selector=".PropertyEditor Button.ResetButton">
    <Setter Property="CornerRadius" Value="12" />
  </Style>
  <Style Selector="Border.Scope-user">
    <Setter Property="Background" Value="#1565C0" />
  </Style>
</Application.Styles>
```

A row's parts:

| Class | What carries it | What the package colours by it |
|---|---|---|
| `PropertyEditor` | The row itself |  |
| `RowDivider` | The border that draws the line below the row | Its line |
| `ResetButton` | The reset button |  |
| `PropertySeverity` | What shows the setting's severity, its glyph scaled from the 14 its markup sets |  |
| `PropertyHeading` | The fill behind the property's name | Its fill |
| `PropertyHeadingLabel` | The property's name | Its text |
| `HeaderAction` | The link beside it to its editor's action |  |
| `HeaderActionLabel` | That link's words |  |
| `PropertyScope` | What shows the scope the value comes from |  |
| `OverriddenLabel` | The word that says the value is overridden |  |
| `ReadOnlyBadge` | What holds a locked row's 🔒 |  |
| `ReadOnlyGlyph` | The 🔒 |  |
| `UndocumentedBadge` | What holds an undocumented setting's 🕵 |  |
| `UndocumentedGlyph` | The 🕵 |  |
| `NewBadge` | A new setting's badge | Its fill |
| `NewBadgeLabel` | Its ✨ and its word | Its text |
| `UnsupportedShapeBadge` | What holds the ⚠ of a value no editor matches |  |
| `UnsupportedShapeGlyph` | The ⚠ |  |
| `PropertyDanger` | What shows the danger's banner |  |
| `PropertyDescription` | The description |  |
| `PropertyInput` | What holds the value's input |  |
| `BooleanInput` | A check box |  |
| `PropertyStatus` | What shows the word beside it |  |
| `StringInput` | A text's box |  |
| `PathInput` | A path's box |  |
| `BrowseButton` | The browse button |  |
| `StrictEnumInput` | The combo box of an enumeration that takes its own values alone |  |
| `StrictEnumOption` | A value in its list |  |
| `FreeFormEnumInput` | The auto-complete box of an enumeration that takes any text |  |
| `FreeFormEnumOption` | A value in its list |  |
| `SuggestionsButton` | The ▾ beside it |  |
| `NumberInput` | A number's box |  |
| `ArrayItemLabel` | A list's item |  |
| `RemoveButton` | The × beside it |  |
| `NewItemInput` | The box for a new item |  |
| `AddButton` | The add button |  |
| `ObjectExpander` | An object's expander |  |
| `InheritedScope` | What shows the scope an inherited value comes from |  |
| `InheritedValue` | The inherited value |  |

The other controls, and what both show:

| Class | What carries it | What the package colours by it |
|---|---|---|
| `LinkifiedText` | A `LinkifiedTextBlock` |  |
| `Link` | An address in it | Its text |
| `Visited` | One that has been opened, beside `Link` | Its text |
| `EnvVar` | An environment variable's name in it | Its text |
| `JsonHighlight` | A `JsonHighlightBlock` |  |
| `JsonHighlightText` | The text inside it |  |
| `JsonKey` | A key in that text | Its text |
| `JsonString` | A string | Its text |
| `JsonNumber` | A number | Its text |
| `JsonKeyword` | `true`, `false` and `null` | Its text |
| `TipCell` | A `TipCell` |  |
| `CopyValueMenu` | The menu `CopyValue` builds for a grid that has none |  |
| `SecondaryText` | Muted text: a description, an inherited value, the word that says a value is overridden | Its text |
| `SeverityGlyph` | A severity's glyph, whatever the severity |  |
| `SeverityCritical` | What carries a critical severity | Its text |
| `SeverityCaution` | What carries one that calls for caution | Its text |
| `SeverityInfo` | What carries an informational one | Its text |
| `SeverityNeutral` | What carries a neutral one | Its text |
| `DangerBanner` | A banner's outline and its tint, beside the class of its severity | Their line, by the severity |
| `BooleanStatus` | The word of a check box's value, whatever the value |  |
| `StatusEnabled` | The word of one that is on | Its text |
| `StatusDisabled` | The word of one that is off | Its text |
| `StatusUnset` | The word of one that is neither | Its text |
| `ScopeBadge` | A scope's badge | Its fill |
| `ScopeBadgeLabel` | The badge's label | Its text |

A style of yours wins over the package's where it comes after the include and its selector names a class
or a state, as those above do. One that names neither, such as `Button`, loses to the package's for
whatever the package sets. What a row's own markup sets on a part, such as the reset button's padding and
its font size, no style replaces.

**To Avalonia's styling, each control is the standard one it derives from.** A `LinkifiedTextBlock` is a
`TextBlock`, a `JsonHighlightBlock` a `ScrollViewer` and a `TipCell` a `ContentControl`: the theme's and
your styles for those reach them, and a style that names the package's own type selects nothing. Select
one as `TextBlock.LinkifiedText`, `ScrollViewer.JsonHighlight` or `ContentControl.TipCell`.

**A severity on a control of your own.** `EditorClasses.Severity`, attached, gives an element the class of
a severity, which sets its foreground. A style of yours gives another property the same colour:

```xml
<Border themes:EditorClasses.Severity="{Binding Severity}" BorderThickness="1">
  <TextBlock Text="{Binding Message}" themes:EditorClasses.Severity="{Binding Severity}" />
</Border>
```

```xml
<Style Selector="Border.SeverityCritical">
  <Setter Property="BorderBrush" Value="{DynamicResource AppSeverityCriticalBrush}" />
</Style>
```

**A scope's badge** carries the class `Scope-` and then the scope's `Id`, as `Scope-user`, by which a host
colours each of its scopes; a badge no style names is filled with `LE.ScopeBadgeBrush`. A selector reads
that class whole where the id holds letters and digits, of any script, `-` and `_`. An id with a space, a
`.`, a `:`, a `#`, a `/` or other punctuation gives a class that no selector in markup can name, and one
written in C# can: `new Style(x => x.OfType<Border>().Class("Scope-my team"))`.

## Templates

Four values each have a data template, so any control that presents content shows one the way a row does:

| Value | Template | What it shows | What a screen reader reads |
|---|---|---|---|
| `AppSeverity` | `AppSeverityTemplate` | The severity's glyph, in its colour, at its severity's scale of the font size it inherits | The severity's word |
| `DangerAssessment` | `DangerAssessmentTemplate` | A banner: the glyph and the explanation, outlined and tinted in the severity's colour | The explanation, with "Critical: …" as its help text |
| `BooleanStatus` | `BooleanStatusTemplate` | Enabled, Disabled or Unset, in the value's colour | The word |
| `IEditorScope` | `EditorScopeTemplate` | A badge holding the scope's display name | The name |

```xml
<ContentControl Content="{Binding Severity}" FontSize="16"
                AutomationProperties.HelpText="{Binding Explanation}" />
```

`Editors.axaml` puts the four in the application's `DataTemplates`, after every template the host declares
there, so a template of yours for one of these values is found first, in a row as well. Content already on
screen keeps the template that built it until its value is presented again. The package keeps its four last
as that collection changes, so code of yours that began to listen to the collection after the include hears
of their moves before it hears of the change that called for them.

Each builds new content for each value, and reads its words as it builds it. A button or a list item that
shows one of the four is named by what it shows, in words, so a screen reader reads a severity's word
twice there, as it does the text of any button. A severity's help text is that of the control whose
template presents it, so set it on that control, as above; an item an `ItemsControl` shows has none. A
control that takes no name from its content, such as a menu item, is named through
`AppSeverityTemplate.Names`, a converter that gives a severity's word:

```xml
<MenuItem Header="{Binding Severity}"
          AutomationProperties.Name="{Binding Severity, Converter={x:Static templates:AppSeverityTemplate.Names}}" />
```

## Links and environment variables

A row's description is a `LinkifiedTextBlock`, which a host can show on its own:

```xml
<controls:LinkifiedTextBlock SourceText="{Binding Description}"
                             AutomationProperties.AutomationId="{Binding DescriptionId}" />
```

Each absolute `http` or `https` address in the text is a link, up to the next white space or mark no address
holds as it is, as `<` or `。`. The full stop, comma, quote or bracket a sentence puts after it is not part of
it; a closing bracket is, where it closes one opened in the address. Tab reaches it, Enter and Space press it,
and UI Automation invokes it. It opens in the user's browser as the press begins. Once it has opened, it takes
the visited colour in that text, and in every text built later in the same process; another text already on
screen keeps its own as it was.

A word that begins with a capital and holds capitals, digits and underscores alone, with a digit or an
underscore among them, reads as an environment variable's name: `EDITOR_HOME` does and so does `UTF8`, and
`PATH` does not. It is plain text until the host sets an `IEnvVarLinks`, of `.Abstractions`:

```csharp
public sealed class EnvVarLinks(MainWindowViewModel main) : IEnvVarLinks
{
    // Null for a word the host knows nothing of, which is a link all the same
    public string? Describe(string name) => main.DescriptionOf(name);

    public void Navigate(string name) => main.ShowEnvironmentVariable(name);
}
```

```xml
<Window controls:LinkifiedTextBlock.EnvVarLinks="{Binding EnvVarLinks}" ...>
```

It is inherited, so set once on a window it reaches every description in it. Each such word is then a link: its
tooltip holds what `Describe` gives, and a press calls `Navigate`. A word that `Describe` gives null for is a
link too, so `Navigate` may be given a name you do not know. Both are called on the UI thread. `Describe` is
asked as a description is built, so a host whose answers change sets another instance.

## Names, tooltips and ids

Every control a person can reach in the package's rows and controls has a name a screen reader reads, a
tooltip, and an automation id, by which a UI test or an agent finds it whatever words it shows. A scroll
bar, its buttons and its thumb have a name and an id, and show the tooltip of what they scroll.

### A row's controls

The value input takes the property's schema path, such as `permissions.defaultMode`, and the row's other
controls add a `#` and what they do:

| Control | Id |
|---|---|
| The value input: a check box, text box, combo box, number box, or an object's expander | `<path>` |
| A free-form enum's value input, an auto-complete box | `<path>#free-form` |
| The description | `<path>#description` |
| An address, and an environment variable that is a link, in the description | `<path>#description#link:<address>`, `<path>#description#env:<name>` |
| The link to its editor's action, beside the name | `<path>#header-action` |
| Reset to the inherited value | `<path>#reset` |
| A path editor's browse button | `<path>#browse` |
| A free-form enum's suggestions button | `<path>#suggestions` |
| A string array's new-item box, and its add button | `<path>#new-item`, `<path>#add` |
| A string array item's remove button | `<path>#remove:<item>` |

Where a row repeats one, the second and each after it is numbered: the second of two equal items has
`#remove2:<item>`, and the second link to one address `#link2:<address>`.

An id is unique among all a row holds, hidden controls included: an enum's row holds a combo box and an
auto-complete box, shows one of them, and gives each an id of its own. Two rows that show one property in
one window repeat each other's ids.

### The other controls

| Control | Its id | Inside it |
|---|---|---|
| `LinkifiedTextBlock` | `LinkifiedText` | `#link:<address>` and `#env:<name>`, after its id |
| `JsonHighlightBlock` | `JsonHighlight` | `#text`, after its id, and its scroll bars |
| The menu item `CopyValue` adds to a grid | `#copy-value`, after the grid's id or, where it has none, `CopyValue` | |

⚠ Those ids are constants, so a window that shows two of a kind repeats them. Give each
`LinkifiedTextBlock` and `JsonHighlightBlock` you show, and each grid with `CopyValue`, an
`AutomationProperties.AutomationId` of its own. Two grids that share one context menu need one each too.

### The parts a theme writes

A theme's template puts controls of its own inside a standard one: a text box's clear button, a number
box's two arrows, every scroll bar. In the package's rows and controls each takes a name and a tooltip,
in the words under "Words", and an id: that of the nearest control above it that has one, then its role,
as `permissions.defaultMode#text#vscroll#up`.

| Part | Role |
|---|---|
| The clear button of a text box, a combo box, a calendar date picker, a date picker or a time picker | `#clear` |
| A text box's reveal button | `#reveal` |
| A number box's two buttons | `#increase`, `#decrease` |
| The box inside a number box, an auto-complete box, a calendar date picker or an editable combo box | `#text` |
| An auto-complete box's list | `#suggestion-list` |
| An expander's header, and a calendar's | `#header` |
| A horizontal scroll bar, and a vertical one | `#hscroll`, `#vscroll` |
| A horizontal bar's buttons, from left to right, and its thumb, after the bar's id | `#left`, `#page-left`, `#page-right`, `#right`, `#thumb` |
| A vertical bar's, from top to bottom, and its thumb | `#up`, `#page-up`, `#page-down`, `#down`, `#thumb` |
| The two buttons that scroll a menu too tall for its window and, from Avalonia 12.2, the popup of Fluent's command bar | `#scroll-up`, `#scroll-down` |
| A slider's track before its thumb and beyond it, and its thumb | `#decrease`, `#increase`, `#thumb` |
| The previous and the next button of a calendar, a pager or a carousel | `#previous`, `#next` |
| The button that opens a calendar date picker, a date picker or a time picker | `#open` |
| The buttons over and under a date or time picker's column, `month`, `day`, `year`, `hour`, `minute`, `second` or `period` | `#<column>-up`, `#<column>-down` |
| A date or time picker's accept and dismiss buttons | `#accept`, `#dismiss` |
| A split button's first and second button | `#primary`, `#more` |
| A command bar's overflow button | `#more` |
| A pager's list of pages, and a carousel's list | `#pages`, `#items` |
| A tree item's chevron, and a grid group's expander | `#expand:<header>` |
| The grip on a table view column's header | `#resize:<header>` |
| A drawer page's toggles, in its compact pane, its top bar and its bottom bar | `#drawer-compact`, `#drawer-top`, `#drawer-bottom` |
| A navigation page's back button | `#back` |

The package's own rows and controls hold the first ten kinds, the tenth in the menu `CopyValue` builds; the
rest are met in an editor of your own, below. A view that runs from right to left mirrors its horizontal bar,
so `#left` is at the bar's right end there.

A part that stands for its control, such as the box a person types in inside a number box, has its
control's name. It is read with its control's help text, or with the error while the value has one, and
shows its control's tooltip. The tooltip of an open list of suggestions opens below the list, or above it
where the window has no room, so that it covers no suggestion.

In these rows and controls the package's styles give a part its name, tooltip and id. A style of yours
replaces one by the rule under "Style classes"; a control theme of yours reaches only what those styles
leave unset. The six names under "Six names, everywhere" are the exception: the package gives each only where
nothing has set it, here too, so any style or control theme of yours that names one of those parts wins.

### An editor of your own in a row

The template you register for an editor of your own shows it inside the package's row. There the parts a
theme writes in Avalonia's standard controls take a name, a tooltip and an id as well, but only where
nothing has set one: what you set stays yours, from your own template, a control theme, a style or code, and
what a theme's template writes stays the theme's, the English names of a scroll bar's parts and of a drawer
page's toggles among them.

- **Where no control above a part has an id, the row's path comes first,** `<path>#clear`, and a part that
  repeats is numbered by the place of its control in the editor, `<path>#clear2`. Such a number moves as the
  controls before it come, go or scroll out of a list that virtualizes its items. Give your own controls
  ids, bound for each item where they repeat, and a UI test can keep them.
- **A part inside an item of a tree, a grid or a table view takes the text its header shows,** as
  `#expand:Models`, so its id stays as the items before it come and go. Two items whose headers show the
  same text, or none, are numbered in their order. An item that is not on screen has no parts yet.
- **A calendar's days are named by their dates,** in the current culture.
- **A name a style of yours binds counts as set from the start,** so a part whose name arrives late has none
  until it does.
- **A control theme you change while a part is shown** replaces what the package gave that part only once
  something about the part changes, such as the property its row shows. A style or a value set from code
  replaces it at once.

What it leaves alone:

- a control of another package, such as `ColorPicker` or `TreeDataGrid`, whose parts you cover with a style
  of your own;
- what a tooltip of yours shows, and what you put in an adorner;
- a name or a tooltip that a control's own code sets, in English: a pager's buttons and pages, and a
  navigation page's back button. To translate one, set it again from your code after the control has;
- the context menu a theme sets on a text box, on text that can be selected or on a scroll bar, which keeps
  the theme's words and ids, in the package's own rows too. One that a style of yours sets there is taken for
  the theme's; one you set on the control itself is not.

Fluent gives the clear and the reveal button of a text box no name, so the package tells each by the control
theme it holds, `FluentTextBoxButton` or `FluentTextBoxToggleButton`. A button of your own in a box's
`InnerRightContent` that holds one of the two is taken for Fluent's, wherever it has no name, tooltip or id
of its own. A host that declares either key leaves Fluent's button as the theme made it.

**A row of your own**, such as a copy of the package's, says so on its root, and what it holds takes the
same:

```xml
<UserControl controls:PropertyEditorWrapper.IsRow="True" ...>
```

Its ids begin with the `Path` of its data, a `PropertyEditorViewModel`. With other data, a part has an id
only where a control above it in the row has one.

### Six names, everywhere

Once `AccessibilityNames.axaml` is loaded, or the first row is built, six parts a theme leaves unnamed have a
name in every window of the application, in a row or not, where nothing has set one: a number box's two
buttons, the box inside a number box and inside an auto-complete box, a tree item's chevron, and an
expander's header. The two boxes and the header take the name of their control.

## Words

Every word the family shows comes from `WrapperStrings`, in the
`Bennewitz.Ninja.ScopedEditors.ViewModels.Localization` namespace. A host replaces any of them by assigning
`WrapperStrings.Resolver` once at start-up, before it builds a view model or loads a theme file. The
resolver is given a key, the name of one of `WrapperStrings`' properties, and returns the host's text for
it, or the key itself for a key the host does not translate, which then shows in English:

```csharp
WrapperStrings.Resolver = key => key switch
{
    nameof(WrapperStrings.LabelReset) => Strings.Reset,
    nameof(WrapperStrings.LabelInherits) => Strings.Inherits, // "(inherits: {0})" in English
    _ => key,
};
```

The words of a row, and of the other controls:

| Key | Where it shows | Default |
|---|---|---|
| `LabelReset` | A row's reset button | Reset |
| `TipResetToInherited` | Its tooltip | Remove this setting at the current scope (inherit from lower scope) |
| `NameSeverityCritical` | What a screen reader reads for a severity's glyph, and the start of a danger's text | Critical |
| `NameSeverityCaution` | The same, for a severity that calls for caution | Caution |
| `NameSeverityInfo` | The same, for an informational one | Info |
| `NameSeverityNeutral` | The same, for a neutral one | Neutral |
| `NameDanger` | The help text of a danger's explanation, `{0}` its severity's word and `{1}` the explanation | {0}: {1} |
| `LabelOverridden` | Beside a row's scope, where another scope sets the value too | (overridden) |
| `NameReadOnly` | The name of a locked row's 🔒 | Read only |
| `TipReadOnly` | Its tooltip | Read only |
| `NameUndocumented` | The name of an undocumented setting's 🕵 | Undocumented |
| `NameNoStructuredEditor` | The name of the ⚠ of a value no editor matches | No matching editor |
| `TipUndocumented` | Its tooltip | Undocumented setting — not in the official documentation |
| `LabelNew` | A new setting's badge, after its ✨, and the badge's name | NEW |
| `TipNewSetting` | Its tooltip | New setting — added since your last session |
| `LabelStatusEnabled` | Beside a check box that is on, and `BoolToStatusTextConverter`'s | Enabled |
| `LabelStatusDisabled` | Beside one that is off | Disabled |
| `LabelStatusUnset` | Beside one that is neither | Unset |
| `LabelNotSet` | An empty input's placeholder, where nothing is inherited | (not set) |
| `LabelInherits` | The same, where a value is inherited, `{0}` the value | (inherits: {0}) |
| `LabelItemCount` | An inherited list's value, `{0}` how many items it has | [{0} item(s)] |
| `LabelBrowse` | A path's browse button | Browse... |
| `TipBrowse` | Its tooltip | Pick the path instead of typing it |
| `TipShowSuggestions` | The tooltip and the name of the ▾ beside an enumeration that takes any text | Show suggestions |
| `NameNewItem` | The name of a list's box for a new item | New item |
| `TipNewItem` | Its tooltip | Type an item to add to the list |
| `LabelAddItemPrompt` | Its placeholder, where the schema gives no example | Add item… |
| `LabelExample` | Its placeholder where the schema gives one, `{0}` the example | e.g. {0} |
| `LabelAdd` | A list's add button | Add |
| `TipAddItem` | Its tooltip | Add the typed item to the list |
| `LabelRemove` | The name of the × beside a list's item | Remove |
| `TipRemoveItem` | Its tooltip | Remove this item from the list |
| `LabelObjectSettings` | An object's header, and its name, `{0}` how many settings it has | {0} settings |
| `TipObjectSettings` | The tooltip of an object's header, and the help text of its expander | Show or hide this object's settings |
| `LabelNoStructuredEditor` | That ⚠'s tooltip, the `UnsupportedShapeNotice` of the package's factory | No structured editor matches this value's shape — it is shown as a plain text box, and what is typed there replaces the value. Register a specialized editor factory to edit it properly. |
| `TipOpenLink` | A link's tooltip and its name, `{0}` the address | Open {0} |
| `NameGoToEnvVar` | The name of an environment variable's link, `{0}` the variable | Go to {0} |
| `TipEnvVar` | Its tooltip, where the host does not describe the variable | {0} — click to go to it |
| `TipEnvVarDescribed` | Its tooltip where the host does, `{1}` the description | {0} ⏎ {1} ⏎⏎ Click to go to it. |
| `NameJson` | `JsonHighlightBlock`'s name | JSON |
| `TipJson` | Its tooltip | Formatted JSON, which you can select and copy |
| `LabelCopyValue` | The menu item `CopyValue` adds to a grid | Copy value |
| `TipCopyValue` | Its tooltip | Copy this cell's value to the clipboard |
| `LabelBytes` | `BytesToHumanReadableConverter`'s text for a size below a kilobyte, `{0}` the number | {0} B |
| `LabelKilobytes` | Its text for one below a megabyte | {0:F1} KB |
| `LabelMegabytes` | Its text for one below a gigabyte | {0:F1} MB |
| `LabelGigabytes` | Its text for a larger one | {0:F2} GB |

The words of the parts a theme writes:

| Key | Where it shows | Default |
|---|---|---|
| `TipClearText` | The tooltip and the name of a text box's clear button | Clear the text |
| `TipRevealText` | The same, of its reveal button | Show or hide the text |
| `TipClearSelection` | The same, of a combo box's clear button | Clear the selection |
| `LabelSpinnerIncrease` | The name of the button that raises a number box's value | Increase value |
| `TipIncrease` | Its tooltip, and the tooltip and the name of a slider's track beyond its thumb | Increase the value |
| `LabelSpinnerDecrease` | The name of the button that lowers a number box's value | Decrease value |
| `TipDecrease` | Its tooltip, and the tooltip and the name of a slider's track before its thumb | Decrease the value |
| `TipSliderThumb` | The name of a slider's thumb, and its tooltip where the theme gives it none | Drag to change the value |
| `TipSuggestionList` | The tooltip and the name of an auto-complete box's list | Suggestions |
| `NameScrollHorizontal` | The name of a horizontal scroll bar | Horizontal |
| `NameScrollVertical` | The name of a vertical one | Vertical |
| `NameScrollColumnLeft` | The name of the button at a horizontal bar's left end | Column left |
| `NameScrollColumnRight` | The name of the one at its right end | Column right |
| `NameScrollPageLeft` | The name of its track to the left of the thumb | Page left |
| `NameScrollPageRight` | The name of its track to the right | Page right |
| `NameScrollLineUp` | The name of the button at a vertical bar's top | Line up |
| `NameScrollLineDown` | The name of the one at its foot | Line down |
| `NameScrollPageUp` | The name of its track above the thumb | Page up |
| `NameScrollPageDown` | The name of its track below | Page down |
| `NameScrollPosition` | The name of a scroll bar's thumb | Position |
| `TipScrollMenuUp` | The tooltip and the name of the button at the top of a menu taller than its window | Scroll the menu up |
| `TipScrollMenuDown` | The same, of the one at its foot | Scroll the menu down |
| `LabelExpandCollapse` | The name of a tree item's chevron and of a grid group's expander | Expand or collapse |
| `TipExpandCollapse` | Their tooltip | Expand or collapse |
| `TipPrevious` | The tooltip of a calendar's, a pager's and a carousel's previous button and of the one over a date or time picker's column, and the name of each but the pager's | Previous |
| `TipNext` | The same, of the next button and of the one under a column | Next |
| `TipCalendarHeader` | The tooltip of a calendar's header | Show the whole year, or the decade |
| `TipOpenCalendar` | The tooltip and the name of a calendar date picker's button | Open the calendar |
| `TipClearDate` | The same, of the clear button of a calendar date picker and of a date picker | Clear the date |
| `TipClearTime` | The same, of a time picker's clear button | Clear the time |
| `TipAccept` | The same, of a date or time picker's accept button | Accept |
| `TipDismiss` | The same, of its dismiss button | Dismiss |
| `TipMoreOptions` | The same, of a split button's second button and of a command bar's overflow button | More options |
| `TipPageList` | The same, of a pager's list of pages | Pages |
| `TipItemList` | The same, of a carousel's list | Items |
| `TipResizeColumn` | The same, of the grip on a table view column's header | Drag to resize the column |

Some keys carry a value, as `{0}` and `{1}`, and the package puts it in with the current culture; a text
that leaves one out shows without its value. `WrapperStrings.NameSeverityFor`, `NameDangerFor`,
`TipOpenLinkFor`, `NameGoToEnvVarFor`, `TipEnvVarFor` and the four from `LabelBytesFor` to
`LabelGigabytesFor` give a host the same text with its values in.

A word is read as what shows it is built: a row's as the row is, a template's with its content, a theme's
part's as it is first shown. A view model reads its words as it computes what holds them, and a converter
at each conversion. So content already built keeps its words. The resolver may be called on any thread,
since a view model may be built off the UI thread: it must return at once, and never wait on the UI thread.

A resolver that throws, or returns null or blank text, or a text whose placeholders cannot be filled, never
fails a row: that word shows its default. The first such failure of each key is handed to
`WrapperStrings.ReportFallback`, with the key, how it failed, `threw`, `gaveNull`, `gaveBlank` or
`badPlaceholder`, and what was thrown. `Editors.axaml` sets one where the host has set none, which writes
the line under "Log lines". A failure before either is set is reported when it happens again.

The package's glyphs, ✨, 🔒, 🕵, ▾, × and the severities' ⊗, ⚠, ● and ○, stay outside the words.

Every key is public and permanent: a word the package stops showing keeps its key, and no key is renamed,
so a resolver written for one version keeps working with every later one. A key a later version adds shows
its default until the resolver maps it.

**Semi's own words** are Semi's: the "day", "month" and "year" of an empty date picker, a text box's context
menu. The names of the months are not among them, and follow the current culture. `SemiBundle.axaml` sets
Semi's words to `en-US`, whatever the system's culture, so that they match the package's. A host that
translates the package's words replaces Semi's as well, with one of the cultures Semi has, after its styles are
loaded:

```csharp
public override void Initialize()
{
    AvaloniaXamlLoader.Load(this);
    SemiTheme.OverrideLocaleResources(this, new CultureInfo("de-DE"));
}
```

## Log lines

The Avalonia package writes three lines, each a Warning in the area `Control` of Avalonia's logger, so each
reaches a host's log through the host's sink for that logger:

| Line | When |
|---|---|
| `[Editor.Strings] key=… reason=…` | A word of the host's failed, and shows its default: `reason` is `threw`, `gaveNull`, `gaveBlank` or `badPlaceholder`. Once for each key |
| `[Editor.LinkFailed] reason=…` | The window's `ILauncher` threw as it was given a link's address, `reason` the type of what was thrown. Avalonia's own for a desktop does not throw: it writes an Error in its area `BclLauncher` and answers false, on which the package writes nothing, and the link does not take the visited colour |
| `[Editor.CopyFailed] reason=…` | A cell's value could not be copied, `reason` the type of what was thrown |

## Upgrading from 2027.1.101

- **A free-form enum's box has an id of its own,** `<path>#free-form`, where it had `<path>`, which is now the
  strict enum's combo box alone. The parts in it follow: the box a person types in is
  `<path>#free-form#text`, where it was `<path>#text`, and its list `<path>#free-form#suggestion-list`. A UI
  test that finds either by its old id finds nothing. The button beside the box keeps `<path>#suggestions`.

## Upgrading from 2026.4.1116

What no longer compiles, or no longer does what it did, and what takes its place:

| In `2026.4.1116` | Now |
|---|---|
| `WrapperStrings` in `Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Localization` | In `Bennewitz.Ninja.ScopedEditors.ViewModels.Localization`, in the `.ViewModels` package |
| `EditorColors.axaml` and `AccessibilityNames.axaml`, included without the Semi bundle | `Editors.axaml` alone, which includes both |
| `LinkifiedTextBlock.EnvVarDescriptionProvider`, and `NavigateToEnvVarMessage`, sent when a variable's name is pressed | `LinkifiedTextBlock.EnvVarLinks`, under "Links and environment variables". Until one is set, a variable's name is plain text |
| `AppSeverityToBrushConverter` | The severity's class, through `EditorClasses.Severity`, or a `ContentControl` whose content is the severity |
| `AppSeverityToBrushConverter.KeyFor` | `EditorColors.AppSeverityCriticalBrush` and its three siblings |
| `AppSeverityToTintBrushConverter` | A `ContentControl` whose content is the `DangerAssessment` |
| `AppSeverityToTintBrushConverter.TintAlpha` | `DangerAssessmentTemplate.TintAlpha` |
| `BoolToStatusBrushConverter` | A `ContentControl` whose content is a `BooleanStatus`, as `BooleanPropertyEditorViewModel.Status` is, or the classes `StatusEnabled`, `StatusDisabled` and `StatusUnset` |
| `ScopeToBrushConverter`, and the key `scope-brush-{id}` it read | A style for the scope's class, such as `Border.Scope-user`, after the include |
| `EnvVarNameToBrushConverter`, which gave every name `#1565C0` | `{StaticResource LE.EnvVarNameToBrush}`, under "Colours", which follows the application's theme, or an instance with a `Brush` of its own; with none, it gives no colour |
| `DefaultPropertyEditorFactory.NoStructuredEditorNotice`, a constant | A property, which gives the host's words and cannot stand where C# asks for a constant |
| `JsonHighlightBlock`, a `UserControl` | A `ScrollViewer` |

- **A description's links are buttons.** Tab stops at each. A press takes the keyboard's focus, as it does
  on any button, so Enter then opens the address again rather than pressing the window's default button. A
  link takes the visited colour once its address has opened, where a press alone gave it. An address that is
  not absolute is plain text, where it was a link that did nothing. A style of yours for a `HyperlinkButton`
  reaches them, and wins over the package's where it has a condition, such as `:pointerover`. An address has a
  tooltip, `Open` and the address, where it had none, and a variable's says "click to go to it", where it said
  "click to navigate to the Environment section". An address ends before the punctuation after it, where it ran
  to the next white space.
- **A row shows two things its editor says, where it showed neither:** `UnsupportedShapeNotice`, as the tooltip
  of a ⚠ after the property's name, and `HeaderActionText`, as a link beside it while there is a
  `HeaderActionCommand`. A host that shows either beside the package's row now shows it twice. The package's own
  notice says now that what is typed replaces the value.
- **The severities, a danger, a status and a scope show through data templates,** under "Templates", in
  every application, window or control that takes `Editors.axaml` or the bundle. A control of yours there
  that presents one of those values shows it as a row does, where it showed the value's own text, and a
  template of yours for one draws it in a row as well.
- **Each colour has a value for Dark.** A link, an opened link, a variable's name, the words Enabled and
  Disabled and `LE.DangerText` take a lighter one there, where each had one value for both themes, and so do
  the severities in a host that declares none of their keys. The word Unset is `#767676` in Light, where it
  was `#9E9E9E`, and so is a scope's badge with no colour of its own. JSON takes its dark colours under any
  theme that inherits Dark. A row's heading has a colour and a fill in a host that declares neither key, and
  its divider and its muted text have theirs under Semi, where they had none.
- **A row reads no key of Fluent's.** Its divider and its muted text took
  `SystemControlForegroundBaseLowBrush` and `SystemControlForegroundBaseMediumBrush`, and take
  `LE.RowDividerBrush` and `LE.SecondaryTextBrush`.
- **The colours are the palette's alone.** Without `EditorColors.axaml`, JSON shows no highlighting and a
  link no colour of its own, where each fell back to one built in.
- **Three controls take the styles of the control they derive from,** under "Style classes": a style that
  names `LinkifiedTextBlock`, `JsonHighlightBlock` or `TipCell` selects nothing, and a theme's and a host's
  styles for a `TextBlock`, a `ScrollViewer` and a `ContentControl` reach them. Under Semi, a disabled
  description takes Semi's disabled colour, and the classes of Semi's `TextBlock` theme style it.
- **`JsonHighlightBlock` is laid out as a scroll viewer.** Its `Content` is its text. A `Padding` set on it
  replaces its own 12, where it was added to it. A border, a corner radius and a content alignment do
  nothing: put a `Border` around it. UI Automation finds it as a scroll viewer, with the scroll pattern. It
  has a tooltip, which opens at the pointer over its text, whatever placement you give it. It shows a text cut
  off right after a backslash, where it threw.
- **A name in the markup is an automation id no more** for a `LinkifiedTextBlock` or a `JsonHighlightBlock`:
  each has a constant, under "The other controls", which `AutomationProperties.AutomationId` replaces.
- **A screen reader, and a UI test, find words where they found symbols** in a row: "Read only" for 🔒,
  "Undocumented" for 🕵, "NEW" for "✨ NEW", a severity's word for its glyph, "3 settings" for an object's
  "3", and "New item" for a list's box, which its placeholder named. A closed combo box reads its value,
  where it read `EnumOption { Value = …`, since `EnumOption.ToString()` gives the option's `Value`.
- **The parts a theme writes have names, tooltips and ids,** under "The parts a theme writes", in the
  package's rows and controls, in the menu `CopyValue` builds and in an editor of your own in a row. A UI
  test that found one by its name in the theme's template, such as `PART_ClearButton`, finds it by its id.
  The tooltip over a number box's two buttons says what each does, where it was the property's description,
  and the box inside a number box or an auto-complete box is read with the description, where it was read
  with its placeholder. In an editor of your own a calendar's days are read by their dates, where each was
  read by its number, and the first button of a split button that has a name by that name, where it was read
  by what it shows. In the package's rows and controls, a scroll bar's buttons and thumb are named in your
  words, where the theme named them in English, and a tooltip, an id, or any name but the six of the next
  point, that your control theme, or a style of yours whose selector names no class or state, gave a part
  loses to the package's.
- **A name you give one of the six parts of `AccessibilityNames.axaml` stays yours,** in the package's rows
  too, where the package's replaced one from a control theme or from a style before the include. A host that
  includes the file in one window alone has the six names in every window. A control whose template was applied
  before the file was loaded keeps its parts unnamed until a template is applied again.
- **The item `CopyValue` adds to a grid's menu has a tooltip and an id,** and takes its words from your
  resolver. From the keyboard it copies the grid's current cell, where it copied the one last right-clicked, or
  nothing.
- **The second of two equal items in a list has an id of its own,** and its remove button removes that item,
  through `StringArrayPropertyEditorViewModel.RemoveItemAtCommand`, where it removed the first.
- **An object's header has a tooltip,** where one given to the row, or to what it is in, showed. 🔒 and 🕵 are
  each in a `Border`, so a host's style for every `Border` reaches those two, but for its fill: theirs is
  transparent, so that their tooltips open between the glyphs' strokes too, and a style that names their class
  replaces it.
- **A resolver that fails costs its word alone.** A throw escaped, and null or a key given back was shown as
  it was; each now gives the key's default.
- **New keys.** `LabelAdd`, `LabelBrowse`, `LabelExpandCollapse`, `LabelOverridden`, `LabelRemove`,
  `LabelReset`, `LabelSpinnerDecrease`, `LabelSpinnerIncrease`, `TipAddItem`, `TipBrowse`, `TipNewItem`,
  `TipNewSetting`, `TipReadOnly`, `TipRemoveItem`, `TipResetToInherited`, `TipShowSuggestions` and
  `TipUndocumented` keep their names; every other key under "Words" is new, and shows its default until your
  resolver maps it.
- **Two converters give the host's words:** `BoolToStatusTextConverter` those of `LabelStatusEnabled`,
  `LabelStatusDisabled` and `LabelStatusUnset`, and `BytesToHumanReadableConverter` those of `LabelBytes`,
  `LabelKilobytes`, `LabelMegabytes` and `LabelGigabytes`. The other converters are as they were.
- **The line a failed copy writes** is `[Editor.CopyFailed] reason=…`, where it was "Copying a cell's value
  to the clipboard failed: …" with the exception.
- **An assembly compiled against `2026.4.1116` is compiled again,** even one that only includes
  `AccessibilityNames.axaml` in its markup, since the methods Avalonia generated for that file are gone.

New, and nothing to change for: `EditorColors` and `EditorClasses`, the four templates, `IEnvVarLinks`,
`PropertyEditorWrapper.IsRow`, `BooleanStatus`, `ObjectPropertyEditorViewModel.SettingsCountText`,
`WrapperStrings.ReportFallback`, and the methods of `WrapperStrings` that fill a value in.

## Upgrading from 2026.4.1110

- **Every input on a property row shows a tooltip.** The value input shows the property's
  description, or its name when the description is missing or blank, and shows it on a locked row
  too, where the input is disabled. The browse button, a string array's remove buttons, its new-item
  box and its add button each show a fixed one.
- **Four new `WrapperStrings` keys** hold those fixed tooltips, and a host overrides them as it does
  the others: `TipBrowse`, `TipRemoveItem`, `TipNewItem` and `TipAddItem`. A host that assigns
  `WrapperStrings.Resolver` answers these four as well, or the tooltips show whatever its resolver
  returns for a key it does not know.

## Upgrading from 2026.3.923

The package keeps its id. Inside it, `2026.3.924` renames the assembly and its namespaces from
`.Avalonia` to `.AvaloniaUI`, because a namespace segment named `Avalonia` shadows Avalonia's own
root namespace. For a consumer, two things change:

- the namespaces: `Bennewitz.Ninja.ScopedEditors.Avalonia.*` → `Bennewitz.Ninja.ScopedEditors.AvaloniaUI.*`,
  in C# `using` directives and XAML `xmlns` declarations alike;
- every `avares://ScopedEditors.Avalonia/…` URI → `avares://ScopedEditors.AvaloniaUI/…`.

⚠ **A stale URI is not silent, and it does not fail the same way everywhere.** A `StyleInclude` in
AXAML fails the build with `AVLN2000`. A `FontFamily` naming one family throws
`InvalidOperationException` the first time text in it is laid out, so a view nobody opens hides it. A
`FontFamily` with a fallback list draws the next face and reports nothing. Search for the old name
rather than waiting for one of those.

`2026.3.924` is also the first release whose assemblies are marked trimmable. CI publishes all three
trimmed, and the only trim warnings are `Avalonia.Controls.DataGrid`'s own.

`2026.3.924` requires **Avalonia 12.1.3 or later** and **Avalonia.Controls.DataGrid 12.1.2 or later**.
Avalonia 12.1.3 fixes UI Automation selection never reaching the client on Windows
([AvaloniaUI/Avalonia#22151](https://github.com/AvaloniaUI/Avalonia/pull/22151)); DataGrid has no
12.1.3, and 12.1.2 is its newest. A host that references either directly at an earlier version fails
restore with `NU1605`, a package downgrade, until it raises that reference.

## Licence

MIT. See [LICENSE](https://github.com/JanusMael/Bennewitz.Ninja.AppKit/blob/main/LICENSE).
