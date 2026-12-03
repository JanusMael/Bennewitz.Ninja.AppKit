using Avalonia.Controls.Templates;
using Bennewitz.Ninja.AppServices.Abstractions;
using Bennewitz.Ninja.AppServices.AvaloniaUI;

namespace AppServices.Tests.Dialogs;

/// <summary>
/// The table of templates: every data template the Avalonia package declares, with what builds it and the sample
/// values it is built for (<c>plans/00006</c>, decisions 7 and 9).
/// </summary>
/// <remarks>
/// For each sample value, <see cref="DialogAccessibilityTests"/> holds the content a template builds to a root whose
/// automation name is not blank and holds no symbol, since a button or a list item showing the value is named by
/// that root; and <see cref="DialogStringsTests"/>, by the maintainer's choice of 2026-12-03, every word the content
/// shows to the host's. A template class the package declares that is missing here fails
/// <see cref="DialogAccessibilityTests.Every_data_template_class_the_package_declares_is_in_the_table"/>. The samples
/// are values the template matches, every one of them where they are as few as a theme mode's.
/// </remarks>
internal static class CommonTemplates
{
    /// <summary>The templates, each with what builds it and the values it is built for.</summary>
    internal static IReadOnlyList<Entry> All { get; } =
    [
        new(typeof(ThemeModeTemplate), () => new ThemeModeTemplate(), [.. ThemeModes.All.Select(mode => (object)mode)]),
    ];

    /// <summary>The entry for the template class named <paramref name="name"/>.</summary>
    internal static Entry Named(string name)
    {
        return All.Single(entry => entry.Type.Name == name);
    }

    /// <summary>A data template class the package declares, what builds it, and the values it is built for.</summary>
    /// <param name="Type">The template's class.</param>
    /// <param name="Build">Builds the template.</param>
    /// <param name="Samples">The values the walks build content for, each one the template matches.</param>
    internal sealed record Entry(Type Type, Func<IDataTemplate> Build, object[] Samples);
}
