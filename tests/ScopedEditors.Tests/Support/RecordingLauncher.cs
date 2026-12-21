using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests;

/// <summary>
/// A launcher that opens nothing: it records each address it is handed, and says of each whether it took it, as the test
/// told it to.
/// </summary>
/// <param name="takes">What it says of every address.</param>
internal sealed class RecordingLauncher(bool takes) : ILauncher
{
    /// <summary>Each address it was handed, as its text spelled it, in order.</summary>
    internal List<string> Launched { get; } = [];

    /// <inheritdoc />
    public Task<bool> LaunchUriAsync(Uri uri)
    {
        Launched.Add(uri.OriginalString);
        return Task.FromResult(takes);
    }

    /// <inheritdoc />
    public Task<bool> LaunchFileAsync(IStorageItem storageItem) => Task.FromResult(false);

    /// <summary>A window whose launcher this is.</summary>
    internal Window NewWindow() => ServingPlatform.NewWindow<ILauncher>(this);
}
