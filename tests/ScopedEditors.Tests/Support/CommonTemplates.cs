using Avalonia.Controls.Templates;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Templates;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests;

/// <summary>
/// The table of templates: every data template the Avalonia package declares, with what builds it and the values it is read
/// with (<c>plans/00010</c>, decision 14).
/// </summary>
/// <remarks>
/// <c>WalkTests</c> reads what each shows for each of its values, and <c>CommonControlTests</c> its root. A template class
/// missing here fails <c>CommonControlTests.Every_data_template_class_the_package_declares_is_in_the_table</c>. What each value
/// shows, its classes, its colours and its sizes are <c>StateTemplateTests</c>' to hold.
/// </remarks>
internal static class CommonTemplates
{
    /// <summary>Why a value is a danger, where the host says.</summary>
    internal const string Why = "«Runs shell commands unattended.»";

    /// <summary>The templates, each with every value of an enum, or one of each kind where there is no end to them.</summary>
    internal static IReadOnlyList<Entry> All { get; } =
    [
        new(typeof(AppSeverityTemplate), () => new AppSeverityTemplate(), [.. Enum.GetValues<AppSeverity>()], []),
        new(typeof(DangerAssessmentTemplate), () => new DangerAssessmentTemplate(),
        [
            .. Enum.GetValues<AppSeverity>().Select(severity => new DangerAssessment(severity, IsDangerNow: true, Why)),
            new DangerAssessment(AppSeverity.Caution, IsDangerNow: true, Explanation: null),
        ], [Why]),
        new(typeof(BooleanStatusTemplate), () => new BooleanStatusTemplate(), [.. Enum.GetValues<BooleanStatus>()], []),
        new(typeof(EditorScopeTemplate), () => new EditorScopeTemplate(),
            [new FakeEditorScope(2, "user", "«USER»"), new FakeEditorScope(4, "team-2", "«Team 2»")], ["«USER»", "«Team 2»"]),
    ];

    /// <summary>The entry for the template class called <paramref name="name"/>.</summary>
    internal static Entry Named(string name) => All.Single(entry => entry.Type.Name == name);

    /// <summary>A data template class the package declares, what builds it, values it matches, and the words they hold, each of which it shows.</summary>
    internal sealed record Entry(Type Type, Func<IDataTemplate> Build, object[] Samples, string[] Given);
}
