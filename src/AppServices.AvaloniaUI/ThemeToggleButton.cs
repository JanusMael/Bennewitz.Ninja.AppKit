using System.ComponentModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Bennewitz.Ninja.AppServices.Abstractions;
using Bennewitz.Ninja.AppServices.AvaloniaUI.Localization;

namespace Bennewitz.Ninja.AppServices.AvaloniaUI;

/// <summary>
/// A button that switches the application between light and dark: it shows the theme a click switches to, and a
/// click switches to it (<c>plans/00006</c>, decision 6).
/// </summary>
/// <remarks>
/// <para>
/// To Avalonia's styling it is a <see cref="Button"/>, its style key: the host's theme for a button styles it, and
/// a host's <c>Button</c> style reaches it. A style naming <c>ThemeToggleButton</c>, <c>:is()</c> included,
/// selects nothing, since a selector reads the style key; a host's style selects it alone as
/// <c>Button.ThemeToggle</c>, by its style class <see cref="StyleClass"/>.
/// </para>
/// <para>
/// Its content is its <see cref="Service"/>'s <see cref="IThemeService.Next"/>, which the button sets: a host sets
/// none. It is shown through the first template for a <see cref="ThemeMode"/> Avalonia finds from the button, as
/// any presenter does: the <see cref="ThemeModeTemplate"/> that <see cref="AvaloniaThemeService"/> puts in the
/// application, or one a host declares on a window or on the application. Only while it is attached and finds
/// none, as under a service of the host's own, does it take <see cref="ThemeModeTemplate"/>'s defaults as its
/// own content template, looking again each time it is attached and each time what it shows changes. A content
/// template the host gives it, on the instance or through a style, is left alone. A click runs
/// <see cref="IThemeService.Toggle"/>.
/// </para>
/// <para>
/// Its automation peer names it by the theme it shows, the theme a click switches to:
/// <see cref="DialogStrings.NameThemeToggleLight"/> or <see cref="DialogStrings.NameThemeToggleDark"/>, read when
/// the name is asked, so the name holds the word its label shows whether or not its template has been applied,
/// and follows each toggle. Its tooltip is <see cref="DialogStrings.TipThemeToggle"/>, read when it is built, and
/// its automation id <see cref="AutomationId"/>. A name the host sets on it, or a label the host names it by, a
/// tooltip and an automation id the host sets on it each win.
/// </para>
/// <para>
/// It reads its service's <see cref="IThemeService.Next"/> when it is given the service, attached or not, so it
/// has its content and its name before it is shown. It listens to the service only while it is attached to a
/// visual tree, following each change the service raises for <see cref="IThemeService.Next"/>, or for every
/// property at once, as <see cref="INotifyPropertyChanged"/> allows. Removed from its window, or left in one that
/// closed, it follows no change of the service, which outlives it, and nothing of the service holds it; attached
/// again, it shows the service's <see cref="IThemeService.Next"/> as it is then. Without a service it shows
/// nothing, and a click switches nothing.
/// </para>
/// <para>
/// ⚠ It belongs to the UI thread, as the application does, and its service raises its changes there.
/// </para>
/// </remarks>
public sealed class ThemeToggleButton : Button
{
    /// <summary>
    /// The style class the button carries, <c>ThemeToggle</c>, by which a host's style selects it alone, as
    /// <c>Button.ThemeToggle</c>.
    /// </summary>
    public const string StyleClass = "ThemeToggle";

    /// <summary>The automation id the button takes unless the host sets one: <c>ThemeToggle</c>.</summary>
    public const string AutomationId = "ThemeToggle";

    /// <summary>Defines the <see cref="Service"/> property.</summary>
    public static readonly StyledProperty<IThemeService?> ServiceProperty =
        AvaloniaProperty.Register<ThemeToggleButton, IThemeService?>(nameof(Service));

    /// <summary>The template the button takes as its own when it finds none for what it shows.</summary>
    private static readonly ThemeModeTemplate Defaults = new();

    /// <summary>The service the button listens to: its <see cref="Service"/> while it is attached, else none.</summary>
    private IThemeService? _listeningTo;

    private bool _attached;

    /// <summary>
    /// Builds the button with its style class, its tooltip, read now, and its automation id. It shows nothing
    /// until it is given a <see cref="Service"/>.
    /// </summary>
    public ThemeToggleButton()
    {
        Classes.Add(StyleClass);
        ToolTip.SetTip(this, DialogStrings.TipThemeToggle);
        AutomationProperties.SetAutomationId(this, AutomationId);
    }

    /// <summary>
    /// The theme service whose <see cref="IThemeService.Next"/> the button shows and whose
    /// <see cref="IThemeService.Toggle"/> a click runs. The button listens to it only while attached to a visual
    /// tree.
    /// </summary>
    public IThemeService? Service
    {
        get => GetValue(ServiceProperty);
        set => SetValue(ServiceProperty, value);
    }

    /// <inheritdoc />
    protected override Type StyleKeyOverride => typeof(Button);

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ServiceProperty)
        {
            if (_attached)
            {
                Listen(Service);
            }

            Show();
        }
    }

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _attached = true;
        Listen(Service);
        Show();
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _attached = false;
        Listen(null);
    }

    /// <summary>Runs the service's <see cref="IThemeService.Toggle"/>, then raises the click as any button does.</summary>
    protected override void OnClick()
    {
        if (IsEffectivelyEnabled)
        {
            Service?.Toggle();
        }

        base.OnClick();
    }

    /// <inheritdoc />
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    /// <summary>Moves the button's handler to <paramref name="service"/>, or takes it away for none.</summary>
    private void Listen(IThemeService? service)
    {
        if (ReferenceEquals(_listeningTo, service))
        {
            return;
        }

        if (_listeningTo is not null)
        {
            _listeningTo.PropertyChanged -= OnServicePropertyChanged;
        }

        _listeningTo = service;
        if (service is not null)
        {
            service.PropertyChanged += OnServicePropertyChanged;
        }
    }

    private void OnServicePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (string.IsNullOrEmpty(e.PropertyName) || e.PropertyName == nameof(IThemeService.Next))
        {
            Show();
        }
    }

    /// <summary>Shows the service's <see cref="IThemeService.Next"/>, or nothing without a service.</summary>
    private void Show()
    {
        if (Service is not { } service)
        {
            ClearValue(ContentProperty);
            return;
        }

        ThemeMode next = service.Next;
        if (_attached)
        {
            ChooseTemplate(next);
        }

        Content = next;
    }

    /// <summary>
    /// Takes <see cref="ThemeModeTemplate"/>'s defaults as the button's content template when no template for
    /// <paramref name="mode"/> is in reach, and gives them up when one is, leaving a host's own alone.
    /// </summary>
    private void ChooseTemplate(ThemeMode mode)
    {
        IDataTemplate? own = ContentTemplate;
        if (own is not null && !ReferenceEquals(own, Defaults))
        {
            return;
        }

        bool inReach = this.FindDataTemplate(mode) is not null;
        if (inReach && own is not null)
        {
            ClearValue(ContentTemplateProperty);
        }
        else if (!inReach && own is null)
        {
            ContentTemplate = Defaults;
        }
    }

    /// <summary>
    /// Names the button by the theme it shows, which a click switches to, unless the host names it
    /// (<c>plans/00006</c>, decision 6).
    /// </summary>
    private sealed class Peer : ButtonAutomationPeer
    {
        public Peer(ThemeToggleButton owner)
            : base(owner)
        {
        }

        protected override string? GetNameCore()
        {
            // The host's name for the button, or the name of the label it names it by, as Avalonia names any control.
            string? named = AutomationProperties.GetName(Owner);
            if (string.IsNullOrWhiteSpace(named) && GetLabeledBy() is { } label)
            {
                named = label.GetName();
            }

            if (!string.IsNullOrWhiteSpace(named))
            {
                return named;
            }

            return Owner.Content switch
            {
                ThemeMode.Light => DialogStrings.NameThemeToggleLight,
                ThemeMode.Dark => DialogStrings.NameThemeToggleDark,
                _ => base.GetNameCore(),
            };
        }
    }
}
