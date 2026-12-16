using System;
using Avalonia.Controls.Templates;
using Avalonia.Logging;
using Avalonia.Styling;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Templates;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

/// <summary>
/// The root of <c>Themes/Editors.axaml</c>, the file that brings everything the editors need from an application but
/// the theme itself: the styles a host includes through <c>SemiBundle.axaml</c>, or alone on another theme, which
/// learn the application or the control whose styles they join and put the package's data templates at the end of its
/// own (<c>plans/00010</c>, decisions 2 and 6).
/// </summary>
/// <remarks>
/// <para>
/// Internal, and named by a file with no <c>x:Class</c>: a class of the file's own would take away the public
/// <c>Build:</c> method through which a host's include builds the file, compiled in the host's assembly or loaded at
/// run time. That method's signature names this type, which the host cannot see, and the runtime takes the call
/// (measured 2026-12-11, Avalonia 12.1.3). Each include builds one of its own.
/// </para>
/// <para>
/// Built, it sets <see cref="WrapperStrings.ReportFallback"/>, where none is set, to <see cref="WriteFallbackLine"/>,
/// so a word whose text fails is reported (decision 8). Each word is read as what shows it is built, none as these
/// styles are.
/// </para>
/// <para>
/// Avalonia tells it of each owner it joins and leaves, however deep in an owner's styles it sits: the bundle's own
/// include of the file among them. An owner that takes data templates, an application or a control, gets the package's
/// at the end of its own through <see cref="TemplatePlacement"/>, once however many of these are in its styles.
/// </para>
/// </remarks>
internal sealed class EditorsStyles : Styles
{
    /// <summary>
    /// The line a word that fell back to its default writes: its key, and how its text failed (decision 11).
    /// </summary>
    internal const string FallbackLine = "[Editor.Strings] key={Key} reason={Reason}";

    /// <summary>The application or the control whose styles this is in, whose data templates it has joined.</summary>
    private IDataTemplateHost? _joined;

    /// <summary>Builds the styles, setting the words' report where none is set.</summary>
    public EditorsStyles()
    {
        WrapperStrings.ReportFallback ??= WriteFallbackLine;
        OwnerChanged += (_, _) => FollowOwner();
    }

    private void FollowOwner()
    {
        if (_joined is not null)
        {
            TemplatePlacement.Leave(_joined);
        }

        _joined = Owner as IDataTemplateHost;
        if (_joined is not null)
        {
            TemplatePlacement.Join(_joined);
        }
    }

    /// <summary>
    /// Writes one Warning through Avalonia's logger for a word that fell back to its default. That logger takes no
    /// exception, so what was thrown is not carried.
    /// </summary>
    internal static void WriteFallbackLine(string key, string reason, Exception? exception)
    {
        Logger.TryGet(LogEventLevel.Warning, LogArea.Control)?.Log(null, FallbackLine, key, reason);
    }
}
