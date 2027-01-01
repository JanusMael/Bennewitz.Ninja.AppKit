using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Bennewitz.Ninja.AppServices.Abstractions.Dialogs;
using Bennewitz.Ninja.AppServices.AvaloniaUI.Localization;

namespace Bennewitz.Ninja.AppServices.AvaloniaUI.Dialogs;

/// <summary>
/// The alert
/// <see cref="AvaloniaDialogService.ShowAlertAsync(string, DialogMessage, DialogCategory)"/> shows: a
/// <see cref="DialogMessage"/>, its category's header and title glyph, and an OK button.
/// </summary>
/// <remarks>
/// A window class a test builds without an owner or a lifetime, as it builds
/// <see cref="FatalErrorDialog"/>; the service shows it over its owner (<c>plans/00007</c>, decision 1).
/// </remarks>
internal sealed class MessageAlertDialog : Window
{
    /// <summary>Builds the alert, unshown.</summary>
    /// <param name="title">The window's title, after its category's glyph, and the header's.</param>
    /// <param name="message">The message shown, its paths, links and code included.</param>
    /// <param name="category">Chooses the header and the title's glyph.</param>
    /// <param name="icon">The window's icon, or <see langword="null"/> to leave the platform's.</param>
    internal MessageAlertDialog(string title, DialogMessage message, DialogCategory category, WindowIcon? icon)
    {
        OkButton = new Button
        {
            Content = DialogStrings.LabelOk,
            // An alert has one answer, so both keys give it. Tab reaches the message first, and every 📋 in it.
            IsDefault = true,
            IsCancel = true,
            HorizontalAlignment = HorizontalAlignment.Center,
            MinWidth = 70,
            Margin = new Thickness(0, 12, 0, 0),
        };
        AutomationProperties.SetAutomationId(OkButton, DialogAutomationIds.Ok);
        ToolTip.SetTip(OkButton, DialogStrings.TipOk);

        Title = DialogChrome.TitleWithGlyph(title, category);
        Width = 520;
        // bumped from 560 → 720 + introduced MinHeight/MinWidth so
        // the resize handles have a sensible operating range.  In its row
        // below, the ScrollViewer stretches to fill the available
        // height as the user drags the bottom edge.
        MaxHeight = DialogLayout.GreatestHeight;
        MinHeight = 160;
        MinWidth = 360;
        SizeToContent = SizeToContent.Height;
        CanResize = true;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        // Use the segment-grouping content helper so Code segments
        // get a framed bordered pane while the explanatory Text segments around
        // them render as plain inline runs.  Pre-fix attempt wrapped the WHOLE
        // content (including the "These errors are in the loaded files..."
        // explanatory paragraph) in the framed pane, which the user pointed out
        // was wrong: only the actual code block should be inside the frame.
        Control messageView = DialogMessageContent.BuildSegmentedDialogContent(message, this);

        // No MaxHeight on the ScrollViewer — its row stretches to
        // fill the window's available height (Window MaxHeight caps the outer dialog).
        ScrollViewer scrollViewer = DialogLayout.Scrolled(messageView);

        // Rows, so that the OK button stays at the bottom edge and the ScrollViewer fills
        // what is left as the dialog is resized, and the message is read before the button.
        Grid body = new() { Margin = new Thickness(16) };
        DialogChrome.AppendCategoryHeader(body, title, category);
        body.Children.Add(scrollViewer);
        body.Children.Add(OkButton);

        Content = DialogLayout.InRows(body);
        if (icon is not null)
        {
            Icon = icon;
        }

        OkButton.Click += (_, _) => Close();
    }

    /// <summary>Closes the alert; Enter and Escape press it.</summary>
    internal Button OkButton { get; }
}
