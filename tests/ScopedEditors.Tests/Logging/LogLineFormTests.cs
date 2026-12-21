using Avalonia.Logging;
using Xunit.Sdk;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Logging;

/// <summary><see cref="LogLineForm"/>, held to what it must refuse, since a check that cannot fail would pass every line.</summary>
public sealed class LogLineFormTests
{
    /// <summary>Lines in the form: a hole bare and one quoted by hand, a word, a number, a truth value, and none of them.</summary>
    public static TheoryData<string, object?[]> InTheForm => new()
    {
        { "[Editor.Strings] key={Key} reason={Reason}", ["TipCopyValue", "gaveNull"] },
        { "[Dialog.Copy] reason=clipboardFailed path=\"{Path}\"", ["C:\\My Files\\a.txt"] },
        { "[App.Smoke] reason=unobservedTaskExceptions count={Count} benign={Benign}", [3, false] },
        { "[App.Exit] reason=hostAborted", [] },
    };

    /// <summary>Templates that are not in it, each with a value for each hole it has.</summary>
    public static TheoryData<string, object?[]> OutOfTheForm => new()
    {
        { "Copying a cell's value to the clipboard failed: {Exception}", ["a"] },
        { "[Editor.CopyFailed]reason={Reason}", ["a"] },
        { "[editor.CopyFailed] reason={Reason}", ["a"] },
        { "[Editor] reason={Reason}", ["a"] },
        { "[Editor.CopyFailed] Reason={Reason}", ["a"] },
        { "[Editor.CopyFailed] reason={Reason} ", ["a"] },
        { "[Editor.CopyFailed]  reason={Reason}", ["a"] },
        { "[Editor.CopyFailed] reason={Reason:l}", ["a"] },
        { "[Editor.CopyFailed] reason=\"{Reason:l}\"", ["a"] },
        { "[Editor.CopyFailed] reason={0}", ["a"] },
        { "[Editor.CopyFailed] reason={@Reason}", ["a"] },
        { "[Editor.CopyFailed] reason={$Reason}", ["a"] },
        { "[Editor.CopyFailed] reason={Cause}", ["a"] },
        { "[Editor.CopyFailed] reason={reason}", ["a"] },
        { "[Editor.CopyFailed] reason={Reason} reason={Reason}", ["a", "a"] },
        { "[Editor.CopyFailed] reason=\"{Reason}", ["a"] },
        { "[Editor.CopyFailed] reason='{Reason}'", ["a"] },
        { "[Editor.CopyFailed] reason=clipboard: closed", [] },
        { "[Editor.CopyFailed] reason={Reason}\n", ["a"] },
        { "[Editor.CopyFailed]\n", [] },
    };

    /// <summary>Values the form does not write, each where its reason is bare: an object, and a text that would run into the next pair.</summary>
    public static TheoryData<object?> NotWritten =>
    [
        (object?)null, new InvalidOperationException("no text"), LogEventLevel.Warning, TimeSpan.FromSeconds(1), DateTime.UnixEpoch, DateTimeOffset.UnixEpoch,
        Guid.Empty, 'a', new[] { 1, 2 }, "", "no text", "\"no\"", "text\n",
    ];

    [Theory]
    [MemberData(nameof(InTheForm))]
    public void A_line_in_the_form_holds(string template, object?[] values)
    {
        LogLineForm.Holds(LogEventLevel.Warning, template, values);
    }

    [Theory]
    [MemberData(nameof(OutOfTheForm))]
    public void A_template_out_of_the_form_is_refused(string template, object?[] values)
    {
        Assert.ThrowsAny<XunitException>(() => LogLineForm.Holds(LogEventLevel.Information, template, values));
    }

    [Theory]
    [MemberData(nameof(NotWritten))]
    public void A_value_the_form_does_not_write_is_refused(object? value)
    {
        Assert.ThrowsAny<XunitException>(() => LogLineForm.Holds(LogEventLevel.Warning, "[Editor.CopyFailed] reason={Reason}", [value]));
    }

    [Fact]
    public void A_line_whose_values_are_not_its_holes_is_refused()
    {
        const string two = "[Editor.Strings] key={Key} reason={Reason}";
        Assert.ThrowsAny<XunitException>(() => LogLineForm.Holds(LogEventLevel.Warning, two, ["TipCopyValue"]));
        Assert.ThrowsAny<XunitException>(() => LogLineForm.Holds(LogEventLevel.Warning, two, ["TipCopyValue", "threw", "more"]));
    }

    [Theory]
    [InlineData(LogEventLevel.Warning)]
    [InlineData(LogEventLevel.Error)]
    [InlineData(LogEventLevel.Fatal)]
    public void A_line_at_Warning_or_above_without_its_reason_is_refused(LogEventLevel level)
    {
        const string without = "[Editor.Strings] key={Key}";
        Assert.ThrowsAny<XunitException>(() => LogLineForm.Holds(level, without, ["TipCopyValue"]));

        // The control: below Warning a line owes none.
        LogLineForm.Holds(LogEventLevel.Information, without, ["TipCopyValue"]);
    }
}
