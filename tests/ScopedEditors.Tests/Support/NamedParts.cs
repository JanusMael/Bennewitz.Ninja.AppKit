using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests;

/// <summary>How a host that names one of the six parts itself does so, where a style of the package's would take the name's place.</summary>
public enum HostsName
{
    /// <summary>In a control theme of its own for the part's control, whose values rank below any style's.</summary>
    ControlTheme,

    /// <summary>In a style of its application's, before the package's files, which a style in them would outrank.</summary>
    StyleBefore,
}

/// <summary>
/// The six parts of a theme's templates the package names wherever they are, a host's controls outside its rows among them
/// (<c>plans/00010</c>, decision 9): what each is named, and that a name a host gives one is the one it keeps.
/// </summary>
internal static class NamedParts
{
    internal const string SpinnerIncrease = "SpinnerIncrease";
    internal const string SpinnerDecrease = "SpinnerDecrease";
    internal const string NumericText = "NumericText";
    internal const string AutoCompleteText = "AutoCompleteText";
    internal const string ExpanderHeader = "ExpanderHeader";
    internal const string TreeChevron = "TreeChevron";

    /// <summary>The name a view gives the control, which a part that stands for it takes.</summary>
    private const string Views = "The view's";

    private const string Hosts = "The host's own";

    private static readonly Dictionary<string, Named> Each = new()
    {
        [SpinnerIncrease] = new(() => new ButtonSpinner(), typeof(RepeatButton), "PART_IncreaseButton", "[LabelSpinnerIncrease]"),
        [SpinnerDecrease] = new(() => new ButtonSpinner(), typeof(RepeatButton), "PART_DecreaseButton", "[LabelSpinnerDecrease]"),
        [NumericText] = new(() => new NumericUpDown(), typeof(TextBox), "PART_TextBox", Word: null),
        [AutoCompleteText] = new(() => new AutoCompleteBox(), typeof(TextBox), "PART_TextBox", Word: null),
        [ExpanderHeader] = new(() => new Expander { Header = new TextBlock { Text = "Shown" } }, typeof(ToggleButton), "ExpanderHeader", Word: null),
        [TreeChevron] = new(() => new TreeViewItem { Header = "Node" }, typeof(ToggleButton), "PART_ExpandCollapseChevron", "[LabelExpandCollapse]"),
    };

    /// <summary>
    /// The part, outside any row, has the package's word, or the name its view gives its control and each one it gives after
    /// that, and no tooltip or id, which a part has in a row alone.
    /// </summary>
    internal static void AssertIsNamed(string part, HostTheme theme)
    {
        Named named = Each[part];
        Palette.Use(Application.Current!, theme);
        WrapperStrings.Resolver = ThemeParts.InBrackets;
        TemplatedControl control = named.Build();
        AutomationProperties.SetName(control, Views);

        ShownContent.WhileShown([Shown(control)], _ =>
        {
            Assert.Equal(new ThemeParts.Part(null, named.Word ?? Views, null), ThemeParts.Read(named.In(control)));

            AutomationProperties.SetName(control, "Renamed");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new ThemeParts.Part(null, named.Word ?? "Renamed", null), ThemeParts.Read(named.In(control)));
        });
    }

    /// <summary>
    /// The part a template applied anew writes is named as the one before it was, which keeps no name: one that followed its
    /// control's would be kept for as long as the control is.
    /// </summary>
    internal static void AssertIsNamedAnew(string part, HostTheme theme)
    {
        Named named = Each[part];
        Palette.Use(Application.Current!, theme);
        WrapperStrings.Resolver = ThemeParts.InBrackets;
        TemplatedControl control = named.Build();
        AutomationProperties.SetName(control, Views);

        ShownContent.WhileShown([Shown(control)], _ =>
        {
            Control before = named.In(control);
            control.Template = new ThemeParts.Again(control.Template!);
            Dispatcher.UIThread.RunJobs();

            Control now = named.In(control);
            Assert.NotSame(before, now);
            Assert.Equal((null, named.Word ?? Views), (AutomationProperties.GetName(before), AutomationProperties.GetName(now)));
        });
    }

    /// <summary>The part keeps a name the host gives it in <paramref name="way"/>.</summary>
    internal static void AssertKeepsTheHosts(string part, HostTheme theme, HostsName way)
    {
        Named named = Each[part];
        Application application = Application.Current!;
        Palette.Use(application, theme);
        TemplatedControl control = named.Build();
        AutomationProperties.SetName(control, Views);
        switch (way)
        {
            case HostsName.ControlTheme:
                Assert.True(application.TryFindResource(control.GetType(), out object? standard));
                control.Theme = new ControlTheme(control.GetType())
                {
                    BasedOn = Assert.IsType<ControlTheme>(standard), Children = { Naming(selector => selector.Nesting()) },
                };
                break;
            case HostsName.StyleBefore:
                application.Styles.Insert(0, Naming(selector => selector.OfType(control.GetType())));
                break;
        }

        ShownContent.WhileShown([Shown(control)], _ => Assert.Equal(new ThemeParts.Part(null, Hosts, null), ThemeParts.Read(named.In(control))));

        Style Naming(Func<Selector?, Selector> owner) =>
            new(selector => owner(selector).Template().OfType(named.Type).Name(named.TemplateName))
            {
                Setters = { new Setter(AutomationProperties.NameProperty, Hosts) },
            };
    }

    private static Control Shown(TemplatedControl control) => control is TreeViewItem item ? new TreeView { Items = { item } } : control;

    /// <summary>One of the parts: the control it is in, how it is found there, and the package's word for it, where it has one.</summary>
    private sealed record Named(Func<TemplatedControl> Build, Type Type, string TemplateName, string? Word)
    {
        internal Control In(TemplatedControl control)
        {
            Control part = Assert.Single(
                control.GetVisualDescendants().OfType<Control>(), found => found.Name == TemplateName && found.TemplatedParent == control);
            Assert.IsAssignableFrom(Type, part);
            return part;
        }
    }
}
