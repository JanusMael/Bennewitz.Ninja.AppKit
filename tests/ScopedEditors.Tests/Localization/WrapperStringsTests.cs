using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Converters;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Localization;

/// <summary>
/// <see cref="WrapperStrings"/> (<c>plans/00010</c>, decision 8): every word a view model or a converter shows is
/// the host's once its resolver gives it, and the package's English until then; a resolver that fails never costs a
/// word, and the first failure of each key is reported once, through <see cref="WrapperStrings.ReportFallback"/>,
/// once a report is set.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="WalkedWordsTests"/> reads the words every view shows. These tests hold the class itself, the words the view
/// models and the converters show, and what a host's broken resolver or broken report costs.
/// </para>
/// <para>
/// The resolver, the report, the keys already reported and the current culture are all static, so each test starts
/// from the defaults and puts all four back in <see cref="Dispose"/>; the assembly runs one test at a time
/// (<c>Parallelization.cs</c>).
/// </para>
/// </remarks>
public sealed class WrapperStringsTests : IDisposable
{
    /// <summary>
    /// <c>plans/00010</c>'s table of words: the seventeen released keys with the defaults they shipped with, then the
    /// sixty-five the plan adds, with its defaults.
    /// </summary>
    internal static readonly (string Key, string Default)[] Declared =
    [
        ("TipResetToInherited", "Remove this setting at the current scope (inherit from lower scope)"),
        ("TipReadOnly", "Read only"),
        ("TipUndocumented", "Undocumented setting — not in the official documentation"),
        ("TipShowSuggestions", "Show suggestions"),
        ("TipNewSetting", "New setting — added since your last session"),
        ("TipBrowse", "Pick the path instead of typing it"),
        ("TipRemoveItem", "Remove this item from the list"),
        ("TipNewItem", "Type an item to add to the list"),
        ("TipAddItem", "Add the typed item to the list"),
        ("LabelOverridden", "(overridden)"),
        ("LabelReset", "Reset"),
        ("LabelSpinnerIncrease", "Increase value"),
        ("LabelSpinnerDecrease", "Decrease value"),
        ("LabelExpandCollapse", "Expand or collapse"),
        ("LabelBrowse", "Browse..."),
        ("LabelAdd", "Add"),
        ("LabelRemove", "Remove"),
        ("LabelNew", "NEW"),
        ("NameReadOnly", "Read only"),
        ("NameUndocumented", "Undocumented"),
        ("NameNoStructuredEditor", "No matching editor"),
        ("NameSeverityCritical", "Critical"),
        ("NameSeverityCaution", "Caution"),
        ("NameSeverityInfo", "Info"),
        ("NameSeverityNeutral", "Neutral"),
        ("NameDanger", "{0}: {1}"),
        ("LabelStatusEnabled", "Enabled"),
        ("LabelStatusDisabled", "Disabled"),
        ("LabelStatusUnset", "Unset"),
        ("LabelNotSet", "(not set)"),
        ("LabelInherits", "(inherits: {0})"),
        ("LabelItemCount", "[{0} item(s)]"),
        ("LabelAddItemPrompt", "Add item…"),
        ("LabelExample", "e.g. {0}"),
        ("NameNewItem", "New item"),
        ("LabelObjectSettings", "{0} settings"),
        ("TipObjectSettings", "Show or hide this object's settings"),
        ("TipOpenLink", "Open {0}"),
        ("NameGoToEnvVar", "Go to {0}"),
        ("LabelNoStructuredEditor", NoStructuredEditor),
        ("TipEnvVar", "{0} — click to go to it"),
        ("TipEnvVarDescribed", "{0}\n{1}\n\nClick to go to it."),
        ("LabelCopyValue", "Copy value"),
        ("TipCopyValue", "Copy this cell's value to the clipboard"),
        ("NameJson", "JSON"),
        ("TipJson", "Formatted JSON, which you can select and copy"),
        ("LabelBytes", "{0} B"),
        ("LabelKilobytes", "{0:F1} KB"),
        ("LabelMegabytes", "{0:F1} MB"),
        ("LabelGigabytes", "{0:F2} GB"),
        ("TipIncrease", "Increase the value"),
        ("TipDecrease", "Decrease the value"),
        ("TipClearText", "Clear the text"),
        ("TipRevealText", "Show or hide the text"),
        ("TipClearSelection", "Clear the selection"),
        ("TipSuggestionList", "Suggestions"),
        ("NameScrollLineUp", "Line up"),
        ("NameScrollLineDown", "Line down"),
        ("NameScrollPageUp", "Page up"),
        ("NameScrollPageDown", "Page down"),
        ("NameScrollColumnLeft", "Column left"),
        ("NameScrollColumnRight", "Column right"),
        ("NameScrollPageLeft", "Page left"),
        ("NameScrollPageRight", "Page right"),
        ("NameScrollPosition", "Position"),
        ("NameScrollHorizontal", "Horizontal"),
        ("NameScrollVertical", "Vertical"),
        ("TipExpandCollapse", "Expand or collapse"),
        ("TipScrollMenuUp", "Scroll the menu up"),
        ("TipScrollMenuDown", "Scroll the menu down"),
        ("TipSliderThumb", "Drag to change the value"),
        ("TipPrevious", "Previous"),
        ("TipNext", "Next"),
        ("TipCalendarHeader", "Show the whole year, or the decade"),
        ("TipOpenCalendar", "Open the calendar"),
        ("TipClearDate", "Clear the date"),
        ("TipClearTime", "Clear the time"),
        ("TipAccept", "Accept"),
        ("TipDismiss", "Dismiss"),
        ("TipMoreOptions", "More options"),
        ("TipPageList", "Pages"),
        ("TipItemList", "Items"),
        ("TipResizeColumn", "Drag to resize the column"),
    ];

    private const string NoStructuredEditor =
        "No structured editor matches this value's shape — it is shown as a plain text box, "
        + "and what is typed there replaces the value. Register a specialized editor factory to edit it properly.";

    private const string Explanation = "Runs shell commands unattended.";

    /// <summary>5½ megabytes of 1,024 kilobytes.</summary>
    private const long MegabytesAndAHalf = (5L * 1024 * 1024) + (512L * 1024);

    /// <summary>3¼ gigabytes of 1,024 megabytes.</summary>
    private const long GigabytesAndAQuarter = (3L * 1024 * 1024 * 1024) + (256L * 1024 * 1024);

    /// <summary>A culture whose decimal separator is a comma, so a number in it cannot pass for the invariant one.</summary>
    private static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");

    /// <summary>
    /// Each word a view model or a converter shows, read as a host's view reads it: what it shows with no resolver,
    /// and what it shows under <see cref="Marker"/>'s, each with a number in <see cref="German"/>.
    /// </summary>
    /// <remarks>
    /// The converters are handed the invariant culture, as a binding may hand them, and show their number in the
    /// current culture all the same, as they did before their words moved here.
    /// </remarks>
    internal static readonly (string What, Func<string?> Read, string English, string Marked)[] Shown =
    [
        ("DangerAccessibleText of a Critical danger", () => Danger(AppSeverity.Critical),
            "Critical: Runs shell commands unattended.",
            "‹NameDanger› ‹NameSeverityCritical› Runs shell commands unattended."),
        ("DangerAccessibleText of a Caution danger", () => Danger(AppSeverity.Caution),
            "Caution: Runs shell commands unattended.",
            "‹NameDanger› ‹NameSeverityCaution› Runs shell commands unattended."),
        ("DangerAccessibleText of an Info danger", () => Danger(AppSeverity.Info),
            "Info: Runs shell commands unattended.",
            "‹NameDanger› ‹NameSeverityInfo› Runs shell commands unattended."),
        ("DangerAccessibleText of a Neutral danger", () => Danger(AppSeverity.Neutral),
            "Neutral: Runs shell commands unattended.",
            "‹NameDanger› ‹NameSeverityNeutral› Runs shell commands unattended."),
        ("DangerAccessibleText of a severity the enum does not declare", () => Danger((AppSeverity)7),
            "7: Runs shell commands unattended.",
            "‹NameDanger› 7 Runs shell commands unattended."),
        ("Watermark with nothing inherited", () => StringEditor(inherited: null).Watermark,
            "(not set)",
            "‹LabelNotSet›"),
        ("Watermark with a value inherited", () => StringEditor(inherited: "opus").Watermark,
            "(inherits: opus)",
            "‹LabelInherits› opus"),
        ("InheritedDisplay of an inherited list", () => ListEditor().InheritedDisplay,
            "[3 item(s)]",
            "‹LabelItemCount› 3"),
        ("Watermark of an inherited list", () => ListEditor().Watermark,
            "(inherits: [3 item(s)])",
            "‹LabelInherits› ‹LabelItemCount› 3"),
        ("Watermark of an empty inherited list", () => EmptyListEditor().Watermark,
            "(not set)",
            "‹LabelNotSet›"),
        ("SettingsCountText of an object of two settings", () => ObjectEditor().SettingsCountText,
            "2 settings",
            "‹LabelObjectSettings› 2"),
        ("AddItemWatermark with an example", () => ListEditor("example.com").AddItemWatermark,
            "e.g. example.com",
            "‹LabelExample› example.com"),
        ("AddItemWatermark with no example", () => ListEditor().AddItemWatermark,
            "Add item…",
            "‹LabelAddItemPrompt›"),
        ("DefaultPropertyEditorFactory.NoStructuredEditorNotice", () => DefaultPropertyEditorFactory.NoStructuredEditorNotice,
            NoStructuredEditor,
            "‹LabelNoStructuredEditor›"),
        ("the notice the editor of a shape with no structured editor carries", UnsupportedShapeNotice,
            NoStructuredEditor,
            "‹LabelNoStructuredEditor›"),
        ("BoolToStatusTextConverter of true", () => Status(true),
            "Enabled",
            "‹LabelStatusEnabled›"),
        ("BoolToStatusTextConverter of false", () => Status(false),
            "Disabled",
            "‹LabelStatusDisabled›"),
        ("BoolToStatusTextConverter of null", () => Status(null),
            "Unset",
            "‹LabelStatusUnset›"),
        ("BytesToHumanReadableConverter.Format of 512 bytes", () => BytesToHumanReadableConverter.Format(512),
            "512 B",
            "‹LabelBytes› 512"),
        ("BytesToHumanReadableConverter.Format of 1,536 bytes", () => BytesToHumanReadableConverter.Format(1536),
            "1,5 KB",
            "‹LabelKilobytes› 1,5"),
        ("BytesToHumanReadableConverter.Format of 5½ megabytes", () => BytesToHumanReadableConverter.Format(MegabytesAndAHalf),
            "5,5 MB",
            "‹LabelMegabytes› 5,5"),
        ("BytesToHumanReadableConverter.Format of 3¼ gigabytes", () => BytesToHumanReadableConverter.Format(GigabytesAndAQuarter),
            "3,25 GB",
            "‹LabelGigabytes› 3,25"),
        ("BytesToHumanReadableConverter of 512 bytes as an int", () => Bytes(512),
            "512 B",
            "‹LabelBytes› 512"),
        ("BytesToHumanReadableConverter of 1,536 bytes as a long", () => Bytes(1536L),
            "1,5 KB",
            "‹LabelKilobytes› 1,5"),
        ("BytesToHumanReadableConverter of 5½ megabytes as a double", () => Bytes((double)MegabytesAndAHalf),
            "5,5 MB",
            "‹LabelMegabytes› 5,5"),
        ("BytesToHumanReadableConverter of 3¼ gigabytes as a long", () => Bytes(GigabytesAndAQuarter),
            "3,25 GB",
            "‹LabelGigabytes› 3,25"),
    ];

    /// <summary>
    /// Each word a value is put in, read with a value, and what it shows by default, a number in <see cref="German"/>.
    /// </summary>
    private static readonly (string Key, Func<string> Read, string Default)[] WithAValue =
    [
        (nameof(WrapperStrings.NameDanger), () => WrapperStrings.NameDangerFor(AppSeverity.Caution, Explanation), "Caution: Runs shell commands unattended."),
        (nameof(WrapperStrings.LabelInherits), () => WrapperStrings.LabelInheritsFor("opus"), "(inherits: opus)"),
        (nameof(WrapperStrings.LabelItemCount), () => WrapperStrings.LabelItemCountFor(3), "[3 item(s)]"),
        (nameof(WrapperStrings.LabelObjectSettings), () => WrapperStrings.LabelObjectSettingsFor(2), "2 settings"),
        (nameof(WrapperStrings.LabelExample), () => WrapperStrings.LabelExampleFor("example.com"), "e.g. example.com"),
        (nameof(WrapperStrings.LabelBytes), () => WrapperStrings.LabelBytesFor(512), "512 B"),
        (nameof(WrapperStrings.LabelKilobytes), () => WrapperStrings.LabelKilobytesFor(1.5), "1,5 KB"),
        (nameof(WrapperStrings.LabelMegabytes), () => WrapperStrings.LabelMegabytesFor(5.5), "5,5 MB"),
        (nameof(WrapperStrings.LabelGigabytes), () => WrapperStrings.LabelGigabytesFor(3.25), "3,25 GB"),
        (nameof(WrapperStrings.TipOpenLink), () => WrapperStrings.TipOpenLinkFor("https://example.com"), "Open https://example.com"),
        (nameof(WrapperStrings.NameGoToEnvVar), () => WrapperStrings.NameGoToEnvVarFor("EDITOR_HOME"), "Go to EDITOR_HOME"),
        (nameof(WrapperStrings.TipEnvVar), () => WrapperStrings.TipEnvVarFor("EDITOR_HOME", null), "EDITOR_HOME — click to go to it"),
        (nameof(WrapperStrings.TipEnvVarDescribed), () => WrapperStrings.TipEnvVarFor("EDITOR_HOME", "Its files."), "EDITOR_HOME\nIts files.\n\nClick to go to it."),
    ];

    private readonly CultureInfo _culture = CultureInfo.CurrentCulture;
    private readonly ConcurrentQueue<(string Key, string Reason, Exception? Exception)> _reports = new();

    public WrapperStringsTests()
    {
        WrapperStrings.ResetForTesting();
    }

    public static TheoryData<string> Failures => new("throws", "gives null", "gives blank text");

    public void Dispose()
    {
        WrapperStrings.ResetForTesting();
        CultureInfo.CurrentCulture = _culture;
    }

    // -----------------------------------------------------------------------
    // The keys
    // -----------------------------------------------------------------------

    [Fact]
    public void Every_key_has_a_property_and_its_default_and_there_is_no_other_key()
    {
        Assert.Equal(
            Declared.Select(declared => declared.Key).Order(StringComparer.Ordinal),
            StringProperties().Select(property => property.Name).Order(StringComparer.Ordinal));

        foreach ((string key, string expected) in Declared)
        {
            Assert.True(expected == Read(key), $"{key} reads \"{Read(key)}\" by default, where the plan gives \"{expected}\".");
        }
    }

    [Fact]
    public void Each_property_asks_the_resolver_for_its_own_name_and_shows_what_it_gives()
    {
        List<string> asked = [];
        WrapperStrings.Resolver = key =>
        {
            asked.Add(key);
            return $"host's {key}";
        };

        foreach (PropertyInfo property in StringProperties())
        {
            asked.Clear();

            Assert.Equal($"host's {property.Name}", property.GetValue(null));
            Assert.Equal([property.Name], asked);
        }
    }

    // -----------------------------------------------------------------------
    // A host's words that fail
    // -----------------------------------------------------------------------

    /// <summary>
    /// Under a resolver that fails, each word, read twice, is its default, and so is each word a value is put in; each
    /// key is reported once, with how its text failed and what was thrown.
    /// </summary>
    [Theory]
    [MemberData(nameof(Failures))]
    public void A_resolver_that_fails_gives_each_word_its_default_and_one_report_for_each_key(string failure)
    {
        CultureInfo.CurrentCulture = German;
        WrapperStrings.ReportFallback = Record;
        WrapperStrings.Resolver = failure switch
        {
            "throws" => key => throw new InvalidOperationException($"no text for {key}"),
            "gives null" => _ => null!,
            var _ => _ => "  ",
        };

        for (int read = 0; read < 2; read++)
        {
            foreach ((string key, string expected) in Declared)
            {
                Assert.Equal(expected, Read(key));
            }

            Assert.Equal(WithAValue.Select(word => word.Default), WithAValue.Select(word => word.Read()));
            Assert.Equal("EDITOR_HOME — click to go to it", WrapperStrings.TipEnvVarFor("EDITOR_HOME", "  "));
        }

        Assert.Equal(
            Declared.Select(declared => declared.Key).Order(StringComparer.Ordinal),
            _reports.Select(report => report.Key).Order(StringComparer.Ordinal));
        string reason = failure switch
        {
            "throws" => "threw",
            "gives null" => "gaveNull",
            var _ => "gaveBlank",
        };
        Assert.All(_reports, report =>
        {
            Assert.Equal(reason, report.Reason);
            if (failure == "throws")
            {
                Assert.IsType<InvalidOperationException>(report.Exception);
            }
            else
            {
                Assert.Null(report.Exception);
            }
        });
    }

    /// <summary>
    /// A host's text with a placeholder its values cannot fill gives the default with the values put in, reported once
    /// with the <see cref="FormatException"/>, for each word a value is put in.
    /// </summary>
    [Fact]
    public void A_text_whose_placeholder_cannot_be_filled_gives_its_default_and_one_report()
    {
        CultureInfo.CurrentCulture = German;
        WrapperStrings.ReportFallback = Record;
        string[] keys = [.. WithAValue.Select(word => word.Key).Order(StringComparer.Ordinal)];
        Assert.Equal(Declared.Where(declared => Holes(declared.Default).Any()).Select(declared => declared.Key).Order(StringComparer.Ordinal), keys);
        WrapperStrings.Resolver = key => keys.Contains(key) ? $"{Marker(key)} {{2}}" : key;

        for (int read = 0; read < 2; read++)
        {
            Assert.Equal(WithAValue.Select(word => word.Default), WithAValue.Select(word => word.Read()));
        }

        Assert.Equal(keys, _reports.Select(report => report.Key).Order(StringComparer.Ordinal));
        Assert.All(_reports, report =>
        {
            Assert.Equal("badPlaceholder", report.Reason);
            Assert.IsType<FormatException>(report.Exception);
        });
    }

    /// <summary>A host's text that leaves its placeholder out shows without the value, unreported.</summary>
    [Fact]
    public void A_text_without_its_placeholder_drops_the_value()
    {
        WrapperStrings.ReportFallback = Record;
        WrapperStrings.Resolver = key => $"host's {key}";

        Assert.Equal(WithAValue.Select(word => $"host's {word.Key}"), WithAValue.Select(word => word.Read()));
        Assert.Empty(_reports);
    }

    [Fact]
    public void A_resolver_that_gives_the_key_back_gives_each_default_unreported()
    {
        CultureInfo.CurrentCulture = German;
        WrapperStrings.ReportFallback = Record;
        WrapperStrings.Resolver = key => key;

        foreach ((string key, string expected) in Declared)
        {
            Assert.Equal(expected, Read(key));
        }

        Assert.Equal("1,5 KB", BytesToHumanReadableConverter.Format(1536));
        Assert.Empty(_reports);
    }

    // -----------------------------------------------------------------------
    // The report
    // -----------------------------------------------------------------------

    /// <summary>
    /// A report that throws costs nothing but the report: each word, read twice, is still its default, and each key
    /// is offered to the report once, its first failure counting as reported though the report threw.
    /// </summary>
    [Fact]
    public void A_report_that_throws_is_swallowed_each_word_still_its_default_and_each_key_offered_once()
    {
        int offered = 0;
        WrapperStrings.ReportFallback = (_, _, _) =>
        {
            offered++;
            throw new InvalidOperationException("the host's report is broken");
        };
        WrapperStrings.Resolver = _ => throw new InvalidOperationException("the host's words are broken");

        for (int read = 0; read < 2; read++)
        {
            foreach ((string key, string expected) in Declared)
            {
                Assert.Equal(expected, Read(key));
            }
        }

        Assert.Equal(Declared.Length, offered);
    }

    /// <summary>
    /// A failure while no report is set gives the default and is not remembered, so the key's next failure, once a
    /// report is set, is reported, and only that one.
    /// </summary>
    [Fact]
    public void A_key_that_failed_before_any_report_was_set_is_reported_at_its_next_failure_after_one_is()
    {
        WrapperStrings.Resolver = _ => throw new InvalidOperationException("the host's words are broken");

        foreach ((string key, string expected) in Declared)
        {
            Assert.Equal(expected, Read(key));
        }

        WrapperStrings.ReportFallback = Record;
        for (int read = 0; read < 2; read++)
        {
            foreach ((string key, string expected) in Declared)
            {
                Assert.Equal(expected, Read(key));
            }
        }

        Assert.Equal(
            Declared.Select(declared => declared.Key).Order(StringComparer.Ordinal),
            _reports.Select(report => report.Key).Order(StringComparer.Ordinal));
        Assert.All(_reports, report => Assert.Equal("threw", report.Reason));
    }

    /// <summary>
    /// Eight threads read every word at once under a resolver that fails, through a report slow enough that the
    /// others fail on each key while its first failure is still being reported: every read gives the default, and
    /// each key is reported once.
    /// </summary>
    /// <remarks>
    /// Each reader is a thread of its own, since eight pool threads waiting at one barrier wait on the pool to grow,
    /// and it records what goes wrong rather than throwing, since a throw on a thread of its own ends the test run.
    /// </remarks>
    [Fact]
    public void Reads_on_several_threads_at_once_give_each_default_and_report_each_key_once()
    {
        const int Readers = 8;
        WrapperStrings.Resolver = _ => throw new InvalidOperationException("the host's words are broken");
        WrapperStrings.ReportFallback = (key, reason, exception) =>
        {
            Thread.Sleep(2);
            Record(key, reason, exception);
        };
        using Barrier start = new(Readers);
        ConcurrentQueue<string> wrong = new();

        Thread[] readers =
        [
            .. Enumerable.Range(0, Readers).Select(reader => new Thread(() =>
            {
                try
                {
                    start.SignalAndWait();
                    foreach ((string key, string expected) in Declared)
                    {
                        string? read = Read(key);
                        if (read != expected)
                        {
                            wrong.Enqueue($"reader {reader} read {key} as \"{read}\"");
                        }
                    }
                }
                catch (Exception exception)
                {
                    wrong.Enqueue($"reader {reader} threw {exception}");
                }
            })),
        ];
        foreach (Thread reader in readers)
        {
            reader.Start();
        }

        foreach (Thread reader in readers)
        {
            Assert.True(reader.Join(TimeSpan.FromSeconds(60)), "A reader did not finish within a minute.");
        }

        Assert.True(wrong.IsEmpty, string.Join("\n", wrong));
        Assert.Equal(
            Declared.Select(declared => declared.Key).Order(StringComparer.Ordinal),
            _reports.Select(report => report.Key).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void ResetForTesting_puts_the_resolver_and_the_report_back_and_forgets_the_keys_reported()
    {
        WrapperStrings.Resolver = _ => throw new InvalidOperationException("the host's words are broken");
        WrapperStrings.ReportFallback = Record;
        Assert.Equal("Reset", WrapperStrings.LabelReset);

        WrapperStrings.ResetForTesting();

        Assert.Null(WrapperStrings.ReportFallback);
        Assert.Equal("Reset", WrapperStrings.Resolver(nameof(WrapperStrings.LabelReset)));

        WrapperStrings.Resolver = _ => throw new InvalidOperationException("the host's words are broken again");
        WrapperStrings.ReportFallback = Record;
        Assert.Equal("Reset", WrapperStrings.LabelReset);
        Assert.Equal([nameof(WrapperStrings.LabelReset), nameof(WrapperStrings.LabelReset)], _reports.Select(report => report.Key));
    }

    // -----------------------------------------------------------------------
    // The words the view models and the converters show
    // -----------------------------------------------------------------------

    [Fact]
    public void With_no_resolver_each_word_a_view_model_or_a_converter_shows_is_the_package_s_English_a_number_in_the_current_culture()
    {
        CultureInfo.CurrentCulture = German;
        WrapperStrings.ReportFallback = Record;

        List<string> wrong =
        [
            .. from shown in Shown
               let read = shown.Read()
               where read != shown.English
               select $"{shown.What} shows \"{read}\" where \"{shown.English}\" is meant",
        ];

        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
        Assert.Empty(_reports);
    }

    [Fact]
    public void Under_a_resolver_that_marks_every_key_each_word_a_view_model_or_a_converter_shows_is_the_host_s_a_number_in_the_current_culture()
    {
        CultureInfo.CurrentCulture = German;
        WrapperStrings.ReportFallback = Record;
        WrapperStrings.Resolver = Marker;

        List<string> wrong =
        [
            .. from shown in Shown
               let read = shown.Read()
               where read != shown.Marked
               select $"{shown.What} shows \"{read}\" where the host's \"{shown.Marked}\" is meant",
        ];

        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
        Assert.Empty(_reports);
    }

    /// <summary>
    /// An empty inherited list shows no count: its <c>InheritedDisplay</c> is null, so no inherited row shows, and its
    /// <c>Watermark</c> is <see cref="WrapperStrings.LabelNotSet"/>'s word, which a row of <see cref="Shown"/> holds.
    /// </summary>
    [Fact]
    public void An_empty_inherited_list_shows_no_count()
    {
        Assert.Null(EmptyListEditor().InheritedDisplay);
    }

    /// <summary>
    /// The nine methods the Avalonia package calls are public. The two packages can resolve at different versions, so
    /// an internal one renamed in one would fail the other at run time (<c>src/AGENTS.md</c>), and the friend grants
    /// let the build compile a call to an internal one, which this test alone sees.
    /// </summary>
    [Fact]
    public void The_nine_methods_the_Avalonia_package_calls_are_public()
    {
        string[] called =
        [
            nameof(WrapperStrings.LabelBytesFor),
            nameof(WrapperStrings.LabelKilobytesFor),
            nameof(WrapperStrings.LabelMegabytesFor),
            nameof(WrapperStrings.LabelGigabytesFor),
            nameof(WrapperStrings.NameSeverityFor),
            nameof(WrapperStrings.NameDangerFor),
            nameof(WrapperStrings.TipOpenLinkFor),
            nameof(WrapperStrings.NameGoToEnvVarFor),
            nameof(WrapperStrings.TipEnvVarFor),
        ];

        Assert.Equal(called, called.Where(name => typeof(WrapperStrings).GetMethod(name, BindingFlags.Public | BindingFlags.Static) is not null));
    }

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    /// <summary>
    /// The text a host's resolver gives for <paramref name="key"/> in the marked test: the key in marks, then each
    /// placeholder of its default, its format included, so the values are put in as the default puts them.
    /// </summary>
    internal static string Marker(string key)
    {
        string[] holes = [.. Holes(DefaultOf(key))];
        return holes.Length == 0 ? $"‹{key}›" : $"‹{key}› {string.Join(' ', holes)}";
    }

    /// <summary>Each placeholder in <paramref name="text"/>, from its opening brace to its closing one.</summary>
    private static IEnumerable<string> Holes(string text)
    {
        for (int start = text.IndexOf('{', StringComparison.Ordinal); start >= 0; start = text.IndexOf('{', start + 1))
        {
            int end = text.IndexOf('}', start);
            yield return text[start..(end + 1)];
        }
    }

    private static string DefaultOf(string key)
    {
        return Declared.Single(declared => declared.Key == key).Default;
    }

    private static PropertyInfo[] StringProperties()
    {
        return
        [
            .. typeof(WrapperStrings).GetProperties(BindingFlags.Public | BindingFlags.Static)
                                     .Where(property => property.PropertyType == typeof(string)),
        ];
    }

    private static string? Read(string key)
    {
        return (string?)typeof(WrapperStrings).GetProperty(key, BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
    }

    /// <summary>The danger text of an editor whose classifier finds a danger of <paramref name="severity"/>.</summary>
    private static string Danger(AppSeverity severity)
    {
        StringPropertyEditorViewModel editor = new(new FakeEditorSchema("settings.shell"), FakeEditorScope.User);
        editor.AttachDangerClassifier(new FakeDangerClassifier(new DangerAssessment(severity, IsDangerNow: true, Explanation)));
        return editor.DangerAccessibleText;
    }

    /// <summary>A string editor at the local scope, inheriting <paramref name="inherited"/> from the user's, or nothing.</summary>
    private static StringPropertyEditorViewModel StringEditor(string? inherited)
    {
        StringPropertyEditorViewModel editor = new(new FakeEditorSchema("settings.model"), FakeEditorScope.Local);
        FakeEditorValue value = new("settings.model");
        if (inherited is not null)
        {
            value.With(FakeEditorScope.User, inherited);
        }

        editor.LoadFromValue(value, FakeEditorScope.Local);
        return editor;
    }

    /// <summary>
    /// A list editor at the local scope, inheriting a list of three from the user's, its schema giving
    /// <paramref name="examples"/>.
    /// </summary>
    private static StringArrayPropertyEditorViewModel ListEditor(params string[] examples)
    {
        FakeEditorSchema schema = new("settings.domains", EditorValueType.StringArray) { Examples = examples };
        StringArrayPropertyEditorViewModel editor = new(schema, FakeEditorScope.Local);
        editor.LoadFromValue(
            new FakeEditorValue("settings.domains").With(FakeEditorScope.User, new List<object?> { "a", "b", "c" }),
            FakeEditorScope.Local);
        return editor;
    }

    /// <summary>A list editor at the local scope, inheriting an empty list from the user's.</summary>
    private static StringArrayPropertyEditorViewModel EmptyListEditor()
    {
        FakeEditorSchema schema = new("settings.domains", EditorValueType.StringArray);
        StringArrayPropertyEditorViewModel editor = new(schema, FakeEditorScope.Local);
        editor.LoadFromValue(
            new FakeEditorValue("settings.domains").With(FakeEditorScope.User, new List<object?>()),
            FakeEditorScope.Local);
        return editor;
    }

    /// <summary>An editor of an object of two settings.</summary>
    private static ObjectPropertyEditorViewModel ObjectEditor() =>
        new(
            new FakeEditorSchema("settings.watcher", EditorValueType.Object),
            FakeEditorScope.User,
            [
                new StringPropertyEditorViewModel(new FakeEditorSchema("settings.watcher.first"), FakeEditorScope.User),
                new StringPropertyEditorViewModel(new FakeEditorSchema("settings.watcher.second"), FakeEditorScope.User),
            ]);

    private static string? UnsupportedShapeNotice()
    {
        return new DefaultPropertyEditorFactory()
               .Create(new FakeEditorSchema("settings.blob", EditorValueType.Complex), null, FakeEditorScope.User)
               .UnsupportedShapeNotice;
    }

    private static string? Status(bool? value)
    {
        return (string?)new BoolToStatusTextConverter().Convert(value, typeof(string), null, CultureInfo.InvariantCulture);
    }

    private static string? Bytes(object value)
    {
        return (string?)BytesToHumanReadableConverter.Instance.Convert(value, typeof(string), null, CultureInfo.InvariantCulture);
    }

    private void Record(string key, string reason, Exception? exception)
    {
        _reports.Enqueue((key, reason, exception));
    }
}
