using System.Reflection;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Controls;

/// <summary>
/// The two badges of a rendered row each name their own scope (<c>plans/00010</c>, decision 6): the one beside the
/// property's name the scope whose value is in effect, and the one below the editor the scope the value is inherited
/// from; each follows a change of it, and is shown, and takes room, only while there is one.
/// </summary>
/// <remarks>
/// A row loaded from a value inherits from the scope in effect, so both badges name one scope there, and either could
/// show the other's with nothing to tell. Here the view model's two properties are set apart.
/// </remarks>
public sealed class PropertyEditorWrapperScopeTests
{
    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    [Fact]
    public Task Each_badge_names_its_own_scope_following_it_and_is_shown_only_while_there_is_one() => Session.Dispatch(() =>
    {
        StringPropertyEditorViewModel vm = new(new FakeEditorSchema("settings.shell"), FakeEditorScope.User);
        PropertyEditorWrapper row = new() { DataContext = vm };

        ShownContent.WhileShown([row], _ =>
        {
            AssertBadges("no value anywhere");

            vm.EffectiveScope = FakeEditorScope.User;
            AssertBadges("a value in effect", "USER");

            vm.InheritedDisplay = "bash";
            vm.InheritedFromScope = FakeEditorScope.Project;
            AssertBadges("a value in effect and one inherited", "USER", "PROJECT");

            vm.EffectiveScope = FakeEditorScope.Local;
            AssertBadges("another scope in effect", "LOCAL", "PROJECT");

            vm.InheritedFromScope = FakeEditorScope.Managed;
            AssertBadges("another scope inherited from", "LOCAL", "MANAGED");

            vm.EffectiveScope = null;
            AssertBadges("none in effect", "MANAGED");

            vm.InheritedFromScope = null;
            AssertBadges("none left");
        });

        void AssertBadges(string with, params string[] expected)
        {
            Dispatcher.UIThread.RunJobs();
            string?[] shown =
            [
                .. row.GetVisualDescendants()
                      .OfType<TextBlock>()
                      .Where(label => label.Classes.Contains(EditorClasses.ScopeBadgeLabel) && label.IsEffectivelyVisible)
                      .Select(label => label.Text),
            ];
            Assert.True(
                expected.SequenceEqual(shown),
                $"With {with}, the row's badges name {(shown.Length == 0 ? "nothing" : string.Join(", ", shown))}, not "
                + $"{(expected.Length == 0 ? "nothing" : string.Join(", ", expected))}.");

            // A control left visible with no scope to show is empty, and still takes the line's spacing.
            row.UpdateLayout();
            StackPanel line = Assert.IsType<StackPanel>(row.FindControl<TextBlock>("PropertyNameLabel")?.Parent?.Parent);
            Assert.All(
                line.Children.Where(part => part.IsVisible),
                part => Assert.True(part.Bounds.Width > 0, $"With {with}, the row's first line keeps room for a {part.GetType().Name} that shows nothing."));
        }
    }, CancellationToken.None);
}
