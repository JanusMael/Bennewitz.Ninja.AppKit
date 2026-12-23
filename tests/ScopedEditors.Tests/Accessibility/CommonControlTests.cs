using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Behaviors;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Accessibility;

/// <summary>
/// The table of controls and the table of templates are whole, and each control and each template in them meets the rules for
/// common controls that its class alone decides (<c>plans/00010</c>, decision 14).
/// </summary>
public sealed class CommonControlTests
{
    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    /// <summary>The rows whose class is a control.</summary>
    public static TheoryData<string> Controls => new(CommonControls.All.Where(entry => typeof(Control).IsAssignableFrom(entry.Type)).Select(entry => entry.Name));

    public static TheoryData<string> Templates => new(CommonTemplates.All.Select(entry => entry.Type.Name));

    [Fact]
    public void Every_control_and_flyout_class_the_package_declares_is_in_the_table()
    {
        Assert.Equal(DeclaredAs(typeof(Control), typeof(FlyoutBase)), NamesOf(CommonControls.All.Select(entry => entry.Type).Where(type => type != typeof(CopyValue))));
    }

    [Fact]
    public void Every_data_template_class_the_package_declares_is_in_the_table()
    {
        Assert.Equal(DeclaredAs(typeof(IDataTemplate)), NamesOf(CommonTemplates.All.Select(entry => entry.Type)));
    }

    /// <summary>
    /// A control is built as its class and carries its style class, by which alone a host's style selects it: its style key is
    /// the standard control's it derives from, whose theme of the host's then styles it, and it sets no template and no theme of
    /// its own. A user control keeps its own type for a key, there being no theme of one to borrow (<c>plans/00010</c>, decision 7).
    /// </summary>
    [Theory]
    [MemberData(nameof(Controls))]
    public Task Each_control_carries_its_style_class_and_is_styled_as_the_standard_control_it_derives_from(string name) => Session.Dispatch(() =>
    {
        CommonControls.Entry entry = CommonControls.Named(name);
        Control built = entry.Build();
        Type standard = entry.Type;
        while (standard.Assembly == entry.Type.Assembly)
        {
            standard = standard.BaseType!;
        }

        Assert.IsType(entry.Type, built);
        Assert.Contains(entry.StyleClass, built.Classes);
        Assert.StartsWith("Avalonia.", standard.Namespace, StringComparison.Ordinal);
        Assert.Equal(standard == typeof(UserControl) ? entry.Type : standard, built.StyleKey);
        Assert.False(built.IsSet(TemplatedControl.TemplateProperty), $"{name} sets a control template of its own.");
        Assert.False(built.IsSet(StyledElement.ThemeProperty), $"{name} sets a control theme of its own.");
    }, CancellationToken.None);

    /// <summary>
    /// What a template builds for each of its values has a root with a name that holds no symbol, by which a button or a list item
    /// that shows the value is named.
    /// </summary>
    [Theory]
    [MemberData(nameof(Templates))]
    public Task Each_template_builds_content_for_each_of_its_values_whose_root_is_named_with_no_symbol(string name) => Session.Dispatch(() =>
    {
        CommonTemplates.Entry entry = CommonTemplates.Named(name);
        IDataTemplate template = entry.Build();

        Assert.IsType(entry.Type, template);
        Assert.NotEmpty(entry.Samples);
        Assert.All(entry.Samples, sample =>
        {
            Assert.True(template.Match(sample), $"{name} does not match {sample}.");
            string? named = ShownContent.PeerName(template.Build(sample)!);
            Assert.False(string.IsNullOrWhiteSpace(named) || Walker.HoldsASymbol(named), $"{name} names the root of {sample} '{named}'.");
        });
    }, CancellationToken.None);

    /// <summary>The classes of the package's that are one of <paramref name="kinds"/>, and that something can build.</summary>
    private static string[] DeclaredAs(params Type[] kinds)
    {
        string[] declared = NamesOf(typeof(PropertyEditorWrapper).Assembly.GetTypes()
                                                                .Where(type => !type.IsAbstract && kinds.Any(kind => kind.IsAssignableFrom(type))));
        Assert.NotEmpty(declared);
        return declared;
    }

    private static string[] NamesOf(IEnumerable<Type> types) => [.. types.Select(type => type.FullName!).Order(StringComparer.Ordinal)];
}
