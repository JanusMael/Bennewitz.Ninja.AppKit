namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Fakes;

/// <summary>
/// Test double for <see cref="IDangerClassifier"/>.
/// Finds the one assessment it holds, whatever it is asked about.
/// </summary>
public sealed class FakeDangerClassifier(DangerAssessment assessment) : IDangerClassifier
{
    /// <summary>What it finds from now on. An editor asks again when its value or its scope changes.</summary>
    public DangerAssessment Assessment { get; set; } = assessment;

    public IReadOnlyCollection<string> ClassifiedPaths => [];

    public DangerAssessment Classify(string path, IEditorScope? scope, object? currentValue)
    {
        return Assessment;
    }
}
