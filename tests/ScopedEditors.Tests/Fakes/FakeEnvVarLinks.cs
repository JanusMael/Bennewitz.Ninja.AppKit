namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Fakes;

/// <summary>
/// Test double for <see cref="IEnvVarLinks"/>.
/// Describes the variables it is given a description for, and records each it is told to go to.
/// </summary>
public sealed class FakeEnvVarLinks : IEnvVarLinks
{
    /// <summary>What it says of each variable; of any other it says nothing.</summary>
    public Dictionary<string, string> Descriptions { get; } = [];

    /// <summary>The variables it was told to go to, in order.</summary>
    public List<string> Navigated { get; } = [];

    public string? Describe(string name)
    {
        return Descriptions.GetValueOrDefault(name);
    }

    public void Navigate(string name)
    {
        Navigated.Add(name);
    }
}
