using System.Collections.Concurrent;
using System.Globalization;

namespace Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

/// <summary>
/// Every word ScopedEditors shows, each one a host replaces through <see cref="Resolver"/>: the view models'
/// words, and those of the Avalonia package's controls, converters and theme files (<c>plans/00010</c>,
/// decision 8). What the host does not replace reads in English.
/// </summary>
/// <remarks>
/// <para>
/// Each property is one word, and its name is its key. A host assigns <see cref="Resolver"/> once at
/// start-up, before it builds a view model or loads the package's markup, maps each key it translates to its
/// own resources with <c>nameof</c>, and returns any other key unchanged:
/// </para>
/// <code>
/// WrapperStrings.Resolver = key => key switch
/// {
///     nameof(WrapperStrings.LabelReset) => Strings.Reset,
///     _ => key,
/// };
/// </code>
/// <para>
/// A word is read each time what shows it computes it: a view model's word when it computes the property that
/// holds it, a converter's each time it converts, and the markup's as the markup is built. So a host sets the
/// resolver before it builds anything that shows one.
/// </para>
/// <para>
/// Some words carry values, as <c>{0}</c> and <c>{1}</c>, each named where its property is. The package puts
/// the values in with the current culture, and a host's text that leaves a placeholder out shows without its
/// value.
/// </para>
/// <para>
/// A host's words never fail a view model or a row. A resolver that throws, or answers null or blank text, or
/// a text whose placeholders cannot be filled, gives that word its default, and the first such failure of each
/// key is reported through <see cref="ReportFallback"/>, once one is set. A key given back has not been
/// translated: its default shows, and nothing is reported.
/// </para>
/// <para>
/// The glyphs stay outside the words: the ✨ beside <see cref="LabelNew"/>, and the 🔒, 🕵 and ⚠ that
/// <see cref="NameReadOnly"/>, <see cref="NameUndocumented"/> and <see cref="NameNoStructuredEditor"/> name.
/// </para>
/// <para>
/// ⚠ No default may name a product. A host that sets no resolver ships these as they are, and a branded default
/// shows another product's name in its own tooltips, visible only on hover. <c>TipUndocumented</c> named one
/// until 2026-08-20; <c>WrapperStringsNeutralityTests</c> holds every default to none.
/// </para>
/// </remarks>
public static class WrapperStrings
{
    // The keys whose failure has been reported, so that each is reported once (plans/00010, decision 8).
    private static readonly ConcurrentDictionary<string, byte> _reported = new(StringComparer.Ordinal);

    /// <summary>
    /// Gives the text of a key, one of this class's property names. The default gives the package's
    /// English, and a host's returns any key it does not translate unchanged.
    /// </summary>
    /// <remarks>
    /// ⚠ It may be called on any thread, since a view model may be built off the UI thread and reads its words
    /// where it is built, and it must return at once: never wait on the UI thread in it.
    /// </remarks>
    public static Func<string, string> Resolver { get; set; } = DefaultResolver;

    /// <summary>
    /// Reports a word that fell back to its default: its key, how its text failed, <c>threw</c>,
    /// <c>gaveNull</c>, <c>gaveBlank</c> or <c>badPlaceholder</c>, and what was thrown, if anything.
    /// <c>Themes/Editors.axaml</c>, which <c>SemiBundle.axaml</c> includes, sets one where none is set when it is
    /// built, before its files read a word, which writes a Warning through Avalonia's logger; a host's own, set
    /// before the theme is built or after, is the one used.
    /// </summary>
    /// <remarks>
    /// Each key is reported once, at its first failure while a report is set. A failure while none is set is
    /// not remembered, so its key is reported at its next failure once one is. It may be called on any thread,
    /// and a throw out of it is swallowed: a host's broken report costs nothing but the report.
    /// </remarks>
    public static Action<string, string, Exception?>? ReportFallback { get; set; }

    /// <summary>Tooltip for the "Reset to inherited value" button.</summary>
    public static string TipResetToInherited => Text(nameof(TipResetToInherited));

    /// <summary>Tooltip for the 🔒 read-only / managed-scope lock icon.</summary>
    public static string TipReadOnly => Text(nameof(TipReadOnly));

    /// <summary>Tooltip for the 🕵 "not in the official docs" indicator.</summary>
    public static string TipUndocumented => Text(nameof(TipUndocumented));

    /// <summary>Tooltip for the free-form enum's "▾ show suggestions" chevron.</summary>
    public static string TipShowSuggestions => Text(nameof(TipShowSuggestions));

    /// <summary>Tooltip for the ✨ NEW-since-last-session badge.</summary>
    public static string TipNewSetting => Text(nameof(TipNewSetting));

    /// <summary>Tooltip for the path editor's Browse button, which opens the host's picker.</summary>
    public static string TipBrowse => Text(nameof(TipBrowse));

    /// <summary>Tooltip for the × button beside each item of a string-array editor.</summary>
    public static string TipRemoveItem => Text(nameof(TipRemoveItem));

    /// <summary>Tooltip for the string-array editor's new-item text box.</summary>
    public static string TipNewItem => Text(nameof(TipNewItem));

    /// <summary>Tooltip for the string-array editor's Add button.</summary>
    public static string TipAddItem => Text(nameof(TipAddItem));

    /// <summary>"(overridden)" label shown next to the scope chiclet when ≥2 scopes have data.</summary>
    public static string LabelOverridden => Text(nameof(LabelOverridden));

    /// <summary>Label for the Reset-to-inherited button.</summary>
    public static string LabelReset => Text(nameof(LabelReset));

    /// <summary>Label for the path editor's folder-picker button.</summary>
    public static string LabelBrowse => Text(nameof(LabelBrowse));

    /// <summary>Label for the string-array editor's add-item button.</summary>
    public static string LabelAdd => Text(nameof(LabelAdd));

    /// <summary>
    /// Screen-reader name for the per-row remove button. Its visible content is the ×
    /// glyph, which assistive technology would otherwise announce literally, so this is
    /// the only thing that makes the control identifiable.
    /// </summary>
    public static string LabelRemove => Text(nameof(LabelRemove));

    /// <summary>
    /// Screen-reader name for a <c>ButtonSpinner</c>'s up button — the one a
    /// <c>NumericUpDown</c> draws. It is in a theme's template, where the markup that hosts the
    /// control cannot name it, so the Avalonia package's <c>Themes/EditorParts.cs</c> does.
    /// </summary>
    public static string LabelSpinnerIncrease => Text(nameof(LabelSpinnerIncrease));

    /// <summary>Screen-reader name for a <c>ButtonSpinner</c>'s down button.</summary>
    public static string LabelSpinnerDecrease => Text(nameof(LabelSpinnerDecrease));

    /// <summary>
    /// Screen-reader name for a <c>TreeViewItem</c>'s expand/collapse chevron.
    /// </summary>
    /// <remarks>
    /// ⚠ <b>Deliberately state-free.</b> The chevron's peer is a
    /// <c>ToggleButtonAutomationPeer</c> and carries <c>IToggleProvider</c>, so the
    /// expanded-or-collapsed state is already reported through the pattern. A name that changed
    /// with the state would have a reader announce it twice, and disagree with the pattern for as
    /// long as the two were out of step.
    /// </remarks>
    public static string LabelExpandCollapse => Text(nameof(LabelExpandCollapse));

    /// <summary>The new-setting badge's word, beside its ✨: "NEW".</summary>
    public static string LabelNew => Text(nameof(LabelNew));

    /// <summary>The name of a read-only row's 🔒: "Read only".</summary>
    public static string NameReadOnly => Text(nameof(NameReadOnly));

    /// <summary>The name of an undocumented setting's 🕵: "Undocumented".</summary>
    public static string NameUndocumented => Text(nameof(NameUndocumented));

    /// <summary>The name of the ⚠ of a value no editor matches, whose tooltip is the notice its editor carries: "No matching editor".</summary>
    public static string NameNoStructuredEditor => Text(nameof(NameNoStructuredEditor));

    /// <summary>The name of <see cref="AppSeverity.Critical"/>, which a danger's text opens with and its glyph is read by: "Critical".</summary>
    public static string NameSeverityCritical => Text(nameof(NameSeverityCritical));

    /// <summary>The name of <see cref="AppSeverity.Caution"/>, which a danger's text opens with and its glyph is read by: "Caution".</summary>
    public static string NameSeverityCaution => Text(nameof(NameSeverityCaution));

    /// <summary>The name of <see cref="AppSeverity.Info"/>, which a danger's text opens with and its glyph is read by: "Info".</summary>
    public static string NameSeverityInfo => Text(nameof(NameSeverityInfo));

    /// <summary>The name of <see cref="AppSeverity.Neutral"/>, which a danger's text opens with and its glyph is read by: "Neutral".</summary>
    public static string NameSeverityNeutral => Text(nameof(NameSeverityNeutral));

    /// <summary>
    /// A danger's text, <see cref="PropertyEditorViewModel.DangerAccessibleText"/>: its severity's name as
    /// <c>{0}</c>, then its explanation as <c>{1}</c>: "{0}: {1}".
    /// </summary>
    public static string NameDanger => Text(nameof(NameDanger));

    /// <summary>The word of a tri-state value that is on: "Enabled".</summary>
    public static string LabelStatusEnabled => Text(nameof(LabelStatusEnabled));

    /// <summary>The word of a tri-state value that is off: "Disabled".</summary>
    public static string LabelStatusDisabled => Text(nameof(LabelStatusDisabled));

    /// <summary>The word of a tri-state value that is neither: "Unset".</summary>
    public static string LabelStatusUnset => Text(nameof(LabelStatusUnset));

    /// <summary><see cref="PropertyEditorViewModel.Watermark"/> where nothing is inherited: "(not set)".</summary>
    public static string LabelNotSet => Text(nameof(LabelNotSet));

    /// <summary>
    /// <see cref="PropertyEditorViewModel.Watermark"/> where a value is inherited, the value as <c>{0}</c>:
    /// "(inherits: {0})".
    /// </summary>
    public static string LabelInherits => Text(nameof(LabelInherits));

    /// <summary>
    /// An inherited list's <see cref="PropertyEditorViewModel.InheritedDisplay"/>, its count as <c>{0}</c>:
    /// "[{0} item(s)]".
    /// </summary>
    public static string LabelItemCount => Text(nameof(LabelItemCount));

    /// <summary>
    /// <see cref="StringArrayPropertyEditorViewModel.AddItemWatermark"/> where the schema gives no example:
    /// "Add item…".
    /// </summary>
    public static string LabelAddItemPrompt => Text(nameof(LabelAddItemPrompt));

    /// <summary>
    /// <see cref="StringArrayPropertyEditorViewModel.AddItemWatermark"/> where the schema gives examples, the
    /// first as <c>{0}</c>: "e.g. {0}".
    /// </summary>
    public static string LabelExample => Text(nameof(LabelExample));

    /// <summary>The name of a list's new-item box: "New item".</summary>
    public static string NameNewItem => Text(nameof(NameNewItem));

    /// <summary>
    /// <see cref="ObjectPropertyEditorViewModel.SettingsCountText"/>, the header of an object's editor and its name, how
    /// many settings the object has as <c>{0}</c>: "{0} settings".
    /// </summary>
    public static string LabelObjectSettings => Text(nameof(LabelObjectSettings));

    /// <summary>The tooltip of an object's editor: "Show or hide this object's settings".</summary>
    public static string TipObjectSettings => Text(nameof(TipObjectSettings));

    /// <summary>A link's tooltip and name, its address as <c>{0}</c>: "Open {0}".</summary>
    public static string TipOpenLink => Text(nameof(TipOpenLink));

    /// <summary>The name of an environment variable's link, the variable as <c>{0}</c>: "Go to {0}".</summary>
    public static string NameGoToEnvVar => Text(nameof(NameGoToEnvVar));

    /// <summary>
    /// <see cref="DefaultPropertyEditorFactory.NoStructuredEditorNotice"/>, the notice an editor shown as a
    /// plain text box carries when no editor matches its value's shape, which its row shows as a tooltip: "No
    /// structured editor matches this value's shape — it is shown as a plain text box, and what is typed there
    /// replaces the value. Register a specialized editor factory to edit it properly.".
    /// </summary>
    public static string LabelNoStructuredEditor => Text(nameof(LabelNoStructuredEditor));

    /// <summary>
    /// The tooltip of an environment variable's link, the variable as <c>{0}</c>: "{0} — click to go to it".
    /// </summary>
    public static string TipEnvVar => Text(nameof(TipEnvVar));

    /// <summary>
    /// The tooltip of an environment variable's link where the host describes it, the variable as <c>{0}</c>
    /// and its description as <c>{1}</c>: "{0}", a line break, "{1}", a blank line and "Click to go to it.".
    /// </summary>
    public static string TipEnvVarDescribed => Text(nameof(TipEnvVarDescribed));

    /// <summary>The menu item that copies a grid cell's value: "Copy value".</summary>
    public static string LabelCopyValue => Text(nameof(LabelCopyValue));

    /// <summary>The tooltip of the menu item that copies a grid cell's value: "Copy this cell's value to the clipboard".</summary>
    public static string TipCopyValue => Text(nameof(TipCopyValue));

    /// <summary>The name of a block of highlighted JSON: "JSON".</summary>
    public static string NameJson => Text(nameof(NameJson));

    /// <summary>The tooltip of a block of highlighted JSON: "Formatted JSON, which you can select and copy".</summary>
    public static string TipJson => Text(nameof(TipJson));

    /// <summary>A size below a kilobyte, its bytes as <c>{0}</c>: "{0} B".</summary>
    public static string LabelBytes => Text(nameof(LabelBytes));

    /// <summary>A size below a megabyte, its kilobytes as <c>{0}</c>: "{0:F1} KB".</summary>
    public static string LabelKilobytes => Text(nameof(LabelKilobytes));

    /// <summary>A size below a gigabyte, its megabytes as <c>{0}</c>: "{0:F1} MB".</summary>
    public static string LabelMegabytes => Text(nameof(LabelMegabytes));

    /// <summary>A size of a gigabyte or more, its gigabytes as <c>{0}</c>: "{0:F2} GB".</summary>
    public static string LabelGigabytes => Text(nameof(LabelGigabytes));

    /// <summary>
    /// The tooltip of a spinner's up button and of a slider's increasing track button, and the name of the
    /// slider's: "Increase the value".
    /// </summary>
    public static string TipIncrease => Text(nameof(TipIncrease));

    /// <summary>
    /// The tooltip of a spinner's down button and of a slider's decreasing track button, and the name of the
    /// slider's: "Decrease the value".
    /// </summary>
    public static string TipDecrease => Text(nameof(TipDecrease));

    /// <summary>The tooltip and name of a text box's clear button: "Clear the text".</summary>
    public static string TipClearText => Text(nameof(TipClearText));

    /// <summary>The tooltip and name of a text box's reveal button: "Show or hide the text".</summary>
    public static string TipRevealText => Text(nameof(TipRevealText));

    /// <summary>The tooltip and name of a combo box's clear button: "Clear the selection".</summary>
    public static string TipClearSelection => Text(nameof(TipClearSelection));

    /// <summary>The tooltip and name of an auto-complete box's list of suggestions: "Suggestions".</summary>
    public static string TipSuggestionList => Text(nameof(TipSuggestionList));

    /// <summary>The name of a scroll bar's line-up button: "Line up".</summary>
    public static string NameScrollLineUp => Text(nameof(NameScrollLineUp));

    /// <summary>The name of a scroll bar's line-down button: "Line down".</summary>
    public static string NameScrollLineDown => Text(nameof(NameScrollLineDown));

    /// <summary>The name of a scroll bar's page-up button: "Page up".</summary>
    public static string NameScrollPageUp => Text(nameof(NameScrollPageUp));

    /// <summary>The name of a scroll bar's page-down button: "Page down".</summary>
    public static string NameScrollPageDown => Text(nameof(NameScrollPageDown));

    /// <summary>The name of a scroll bar's column-left button: "Column left".</summary>
    public static string NameScrollColumnLeft => Text(nameof(NameScrollColumnLeft));

    /// <summary>The name of a scroll bar's column-right button: "Column right".</summary>
    public static string NameScrollColumnRight => Text(nameof(NameScrollColumnRight));

    /// <summary>The name of a scroll bar's page-left button: "Page left".</summary>
    public static string NameScrollPageLeft => Text(nameof(NameScrollPageLeft));

    /// <summary>The name of a scroll bar's page-right button: "Page right".</summary>
    public static string NameScrollPageRight => Text(nameof(NameScrollPageRight));

    /// <summary>The name of a scroll bar's thumb: "Position".</summary>
    public static string NameScrollPosition => Text(nameof(NameScrollPosition));

    /// <summary>The name of a horizontal scroll bar: "Horizontal".</summary>
    public static string NameScrollHorizontal => Text(nameof(NameScrollHorizontal));

    /// <summary>The name of a vertical scroll bar: "Vertical".</summary>
    public static string NameScrollVertical => Text(nameof(NameScrollVertical));

    /// <summary>
    /// The tooltip of a tree item's chevron and of a grid group header's expander, which
    /// <see cref="LabelExpandCollapse"/> names: "Expand or collapse".
    /// </summary>
    public static string TipExpandCollapse => Text(nameof(TipExpandCollapse));

    /// <summary>The tooltip and name of a menu's button that scrolls it up: "Scroll the menu up".</summary>
    public static string TipScrollMenuUp => Text(nameof(TipScrollMenuUp));

    /// <summary>The tooltip and name of a menu's button that scrolls it down: "Scroll the menu down".</summary>
    public static string TipScrollMenuDown => Text(nameof(TipScrollMenuDown));

    /// <summary>
    /// The name of a slider's thumb, and its tooltip but on a slider whose thumb shows its value: "Drag to change
    /// the value".
    /// </summary>
    public static string TipSliderThumb => Text(nameof(TipSliderThumb));

    /// <summary>
    /// The tooltip of a calendar's previous arrow, of the button over a date or time picker's column that goes to
    /// its previous value, and of a pager's and a carousel's previous button, and the name of each but the pager's,
    /// which its code names: "Previous".
    /// </summary>
    public static string TipPrevious => Text(nameof(TipPrevious));

    /// <summary>
    /// The tooltip of a calendar's next arrow, of the button over a date or time picker's column that goes to its
    /// next value, and of a pager's and a carousel's next button, and the name of each but the pager's, which its
    /// code names: "Next".
    /// </summary>
    public static string TipNext => Text(nameof(TipNext));

    /// <summary>The tooltip of a calendar's header: "Show the whole year, or the decade".</summary>
    public static string TipCalendarHeader => Text(nameof(TipCalendarHeader));

    /// <summary>The tooltip and name of a calendar date picker's drop-down button: "Open the calendar".</summary>
    public static string TipOpenCalendar => Text(nameof(TipOpenCalendar));

    /// <summary>The tooltip and name of the clear button of a calendar date picker and a date picker: "Clear the date".</summary>
    public static string TipClearDate => Text(nameof(TipClearDate));

    /// <summary>The tooltip and name of a time picker's clear button: "Clear the time".</summary>
    public static string TipClearTime => Text(nameof(TipClearTime));

    /// <summary>The tooltip and name of a date or time picker's accept button: "Accept".</summary>
    public static string TipAccept => Text(nameof(TipAccept));

    /// <summary>The tooltip and name of a date or time picker's dismiss button: "Dismiss".</summary>
    public static string TipDismiss => Text(nameof(TipDismiss));

    /// <summary>The tooltip and name of a split button's second button and a command bar's overflow button: "More options".</summary>
    public static string TipMoreOptions => Text(nameof(TipMoreOptions));

    /// <summary>The tooltip and name of a pager's list of pages: "Pages".</summary>
    public static string TipPageList => Text(nameof(TipPageList));

    /// <summary>The tooltip and name of a carousel's list: "Items".</summary>
    public static string TipItemList => Text(nameof(TipItemList));

    /// <summary>The tooltip and name of a table view column header's grip: "Drag to resize the column".</summary>
    public static string TipResizeColumn => Text(nameof(TipResizeColumn));

    /// <summary><see cref="LabelBytes"/>, with <paramref name="bytes"/> put in.</summary>
    /// <param name="bytes">The size, in bytes.</param>
    /// <returns>The host's text, or its default where the host's cannot take the value.</returns>
    public static string LabelBytesFor(long bytes) => Filled(nameof(LabelBytes), bytes);

    /// <summary><see cref="LabelKilobytes"/>, with <paramref name="kilobytes"/> put in.</summary>
    /// <param name="kilobytes">The size, in kilobytes of 1,024 bytes.</param>
    /// <returns>The host's text, or its default where the host's cannot take the value.</returns>
    public static string LabelKilobytesFor(double kilobytes) => Filled(nameof(LabelKilobytes), kilobytes);

    /// <summary><see cref="LabelMegabytes"/>, with <paramref name="megabytes"/> put in.</summary>
    /// <param name="megabytes">The size, in megabytes of 1,024 kilobytes.</param>
    /// <returns>The host's text, or its default where the host's cannot take the value.</returns>
    public static string LabelMegabytesFor(double megabytes) => Filled(nameof(LabelMegabytes), megabytes);

    /// <summary><see cref="LabelGigabytes"/>, with <paramref name="gigabytes"/> put in.</summary>
    /// <param name="gigabytes">The size, in gigabytes of 1,024 megabytes.</param>
    /// <returns>The host's text, or its default where the host's cannot take the value.</returns>
    public static string LabelGigabytesFor(double gigabytes) => Filled(nameof(LabelGigabytes), gigabytes);

    /// <summary>
    /// The name of <paramref name="severity"/>: <see cref="NameSeverityCritical"/>, <see cref="NameSeverityCaution"/>,
    /// <see cref="NameSeverityInfo"/> or <see cref="NameSeverityNeutral"/>.
    /// </summary>
    /// <param name="severity">The severity.</param>
    /// <returns>Its word; a value the enum does not declare is named by its number.</returns>
    public static string NameSeverityFor(AppSeverity severity)
    {
        return severity switch
        {
            AppSeverity.Critical => NameSeverityCritical,
            AppSeverity.Caution => NameSeverityCaution,
            AppSeverity.Info => NameSeverityInfo,
            AppSeverity.Neutral => NameSeverityNeutral,
            var other => other.ToString(),
        };
    }

    /// <summary>
    /// <see cref="NameDanger"/>, with the name of <paramref name="severity"/> and <paramref name="explanation"/> put in.
    /// </summary>
    /// <param name="severity">The danger's severity.</param>
    /// <param name="explanation">The danger's explanation.</param>
    /// <returns>The host's text, or its default where the host's cannot take the values.</returns>
    public static string NameDangerFor(AppSeverity severity, string explanation) =>
        Filled(nameof(NameDanger), NameSeverityFor(severity), explanation);

    /// <summary><see cref="TipOpenLink"/>, with <paramref name="address"/> put in.</summary>
    /// <param name="address">The link's address, as the text spells it.</param>
    /// <returns>The host's text, or its default where the host's cannot take the value.</returns>
    public static string TipOpenLinkFor(string address) => Filled(nameof(TipOpenLink), address);

    /// <summary><see cref="NameGoToEnvVar"/>, with <paramref name="name"/> put in.</summary>
    /// <param name="name">The variable's name.</param>
    /// <returns>The host's text, or its default where the host's cannot take the value.</returns>
    public static string NameGoToEnvVarFor(string name) => Filled(nameof(NameGoToEnvVar), name);

    /// <summary>
    /// <see cref="TipEnvVarDescribed"/>, with <paramref name="name"/> and <paramref name="description"/> put in, or
    /// <see cref="TipEnvVar"/> with the name alone where the host has no description.
    /// </summary>
    /// <param name="name">The variable's name.</param>
    /// <param name="description">What the host says it is for; null or blank for nothing.</param>
    /// <returns>The host's text, or its default where the host's cannot take the values.</returns>
    public static string TipEnvVarFor(string name, string? description) =>
        string.IsNullOrWhiteSpace(description)
            ? Filled(nameof(TipEnvVar), name)
            : Filled(nameof(TipEnvVarDescribed), name, description);

    /// <summary><see cref="LabelInherits"/>, with <paramref name="value"/> put in.</summary>
    internal static string LabelInheritsFor(string value) => Filled(nameof(LabelInherits), value);

    /// <summary><see cref="LabelItemCount"/>, with <paramref name="count"/> put in.</summary>
    internal static string LabelItemCountFor(int count) => Filled(nameof(LabelItemCount), count);

    /// <summary><see cref="LabelObjectSettings"/>, with <paramref name="count"/> put in.</summary>
    internal static string LabelObjectSettingsFor(int count) => Filled(nameof(LabelObjectSettings), count);

    /// <summary><see cref="LabelExample"/>, with <paramref name="example"/> put in.</summary>
    internal static string LabelExampleFor(string example) => Filled(nameof(LabelExample), example);

    /// <summary>
    /// Puts the default <see cref="Resolver"/> back, sets no <see cref="ReportFallback"/>, and forgets which
    /// keys have failed. Test-only.
    /// </summary>
    internal static void ResetForTesting()
    {
        Resolver = DefaultResolver;
        ReportFallback = null;
        _reported.Clear();
    }

    /// <summary>
    /// The host's text for <paramref name="key"/>, or its default when the resolver throws, gives null or
    /// blank text, or gives the key back.
    /// </summary>
    private static string Text(string key)
    {
        string fallback = DefaultResolver(key);
        string? text;
        try
        {
            text = Resolver(key);
        }
        catch (Exception exception)
        {
            Report(key, "threw", exception);
            return fallback;
        }

        if (text is null)
        {
            Report(key, "gaveNull", null);
            return fallback;
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            Report(key, "gaveBlank", null);
            return fallback;
        }

        // A key given back has not been translated: the host maps only what it translates.
        return string.Equals(text, key, StringComparison.Ordinal) ? fallback : text;
    }

    /// <summary>
    /// The text of <paramref name="key"/> with <paramref name="values"/> put in, in the current culture, or its
    /// default's when the host's text cannot take them.
    /// </summary>
    private static string Filled(string key, params object?[] values)
    {
        string text = Text(key);
        try
        {
            return string.Format(CultureInfo.CurrentCulture, text, values);
        }
        catch (FormatException exception)
        {
            Report(key, "badPlaceholder", exception);
            return string.Format(CultureInfo.CurrentCulture, DefaultResolver(key), values);
        }
    }

    /// <summary>
    /// Reports the first failure of <paramref name="key"/> while a report is set, and nothing for the next. A
    /// failure while none is set is not remembered.
    /// </summary>
    /// <param name="key">The key whose text failed.</param>
    /// <param name="reason">How it failed: <c>threw</c>, <c>gaveNull</c>, <c>gaveBlank</c> or <c>badPlaceholder</c>.</param>
    /// <param name="exception">What the resolver, or the text's format, threw, if anything.</param>
    private static void Report(string key, string reason, Exception? exception)
    {
        Action<string, string, Exception?>? report = ReportFallback;
        if (report is null || !_reported.TryAdd(key, 0))
        {
            return;
        }

        try
        {
            report(key, reason, exception);
        }
        catch (Exception)
        {
            // ⛔ A host's broken report must not cost the word, nor the row that shows it.
        }
    }

    private static string DefaultResolver(string key)
    {
        return key switch
        {
            nameof(TipResetToInherited) => "Remove this setting at the current scope (inherit from lower scope)",
            nameof(TipReadOnly) => "Read only",
            nameof(TipUndocumented) => "Undocumented setting — not in the official documentation",
            nameof(TipShowSuggestions) => "Show suggestions",
            nameof(TipNewSetting) => "New setting — added since your last session",
            nameof(TipBrowse) => "Pick the path instead of typing it",
            nameof(TipRemoveItem) => "Remove this item from the list",
            nameof(TipNewItem) => "Type an item to add to the list",
            nameof(TipAddItem) => "Add the typed item to the list",
            nameof(LabelOverridden) => "(overridden)",
            nameof(LabelReset) => "Reset",
            nameof(LabelSpinnerIncrease) => "Increase value",
            nameof(LabelSpinnerDecrease) => "Decrease value",
            nameof(LabelExpandCollapse) => "Expand or collapse",
            nameof(LabelBrowse) => "Browse...",
            nameof(LabelAdd) => "Add",
            nameof(LabelRemove) => "Remove",
            nameof(LabelNew) => "NEW",
            nameof(NameReadOnly) => "Read only",
            nameof(NameUndocumented) => "Undocumented",
            nameof(NameNoStructuredEditor) => "No matching editor",
            nameof(NameSeverityCritical) => "Critical",
            nameof(NameSeverityCaution) => "Caution",
            nameof(NameSeverityInfo) => "Info",
            nameof(NameSeverityNeutral) => "Neutral",
            nameof(NameDanger) => "{0}: {1}",
            nameof(LabelStatusEnabled) => "Enabled",
            nameof(LabelStatusDisabled) => "Disabled",
            nameof(LabelStatusUnset) => "Unset",
            nameof(LabelNotSet) => "(not set)",
            nameof(LabelInherits) => "(inherits: {0})",
            nameof(LabelItemCount) => "[{0} item(s)]",
            nameof(LabelAddItemPrompt) => "Add item…",
            nameof(LabelExample) => "e.g. {0}",
            nameof(NameNewItem) => "New item",
            nameof(LabelObjectSettings) => "{0} settings",
            nameof(TipObjectSettings) => "Show or hide this object's settings",
            nameof(TipOpenLink) => "Open {0}",
            nameof(NameGoToEnvVar) => "Go to {0}",
            nameof(LabelNoStructuredEditor) =>
                "No structured editor matches this value's shape — it is shown as a plain text box, "
                + "and what is typed there replaces the value. Register a specialized editor factory to edit it properly.",
            nameof(TipEnvVar) => "{0} — click to go to it",
            nameof(TipEnvVarDescribed) => "{0}\n{1}\n\nClick to go to it.",
            nameof(LabelCopyValue) => "Copy value",
            nameof(TipCopyValue) => "Copy this cell's value to the clipboard",
            nameof(NameJson) => "JSON",
            nameof(TipJson) => "Formatted JSON, which you can select and copy",
            nameof(LabelBytes) => "{0} B",
            nameof(LabelKilobytes) => "{0:F1} KB",
            nameof(LabelMegabytes) => "{0:F1} MB",
            nameof(LabelGigabytes) => "{0:F2} GB",
            nameof(TipIncrease) => "Increase the value",
            nameof(TipDecrease) => "Decrease the value",
            nameof(TipClearText) => "Clear the text",
            nameof(TipRevealText) => "Show or hide the text",
            nameof(TipClearSelection) => "Clear the selection",
            nameof(TipSuggestionList) => "Suggestions",
            nameof(NameScrollLineUp) => "Line up",
            nameof(NameScrollLineDown) => "Line down",
            nameof(NameScrollPageUp) => "Page up",
            nameof(NameScrollPageDown) => "Page down",
            nameof(NameScrollColumnLeft) => "Column left",
            nameof(NameScrollColumnRight) => "Column right",
            nameof(NameScrollPageLeft) => "Page left",
            nameof(NameScrollPageRight) => "Page right",
            nameof(NameScrollPosition) => "Position",
            nameof(NameScrollHorizontal) => "Horizontal",
            nameof(NameScrollVertical) => "Vertical",
            nameof(TipExpandCollapse) => "Expand or collapse",
            nameof(TipScrollMenuUp) => "Scroll the menu up",
            nameof(TipScrollMenuDown) => "Scroll the menu down",
            nameof(TipSliderThumb) => "Drag to change the value",
            nameof(TipPrevious) => "Previous",
            nameof(TipNext) => "Next",
            nameof(TipCalendarHeader) => "Show the whole year, or the decade",
            nameof(TipOpenCalendar) => "Open the calendar",
            nameof(TipClearDate) => "Clear the date",
            nameof(TipClearTime) => "Clear the time",
            nameof(TipAccept) => "Accept",
            nameof(TipDismiss) => "Dismiss",
            nameof(TipMoreOptions) => "More options",
            nameof(TipPageList) => "Pages",
            nameof(TipItemList) => "Items",
            nameof(TipResizeColumn) => "Drag to resize the column",
            var _ => key,
        };
    }
}
