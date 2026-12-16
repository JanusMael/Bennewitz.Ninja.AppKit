using System.Reflection;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Platform;
using Avalonia.Platform.Storage;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests;

/// <summary>
/// A launcher that opens nothing: it records each address it is handed, and says of each whether it took it, as the test
/// told it to.
/// </summary>
/// <param name="takes">What it says of every address.</param>
/// <remarks>
/// A window asks its platform for its launcher, and the headless platform has none. <see cref="NewWindow"/> gives a window
/// a platform that answers with this one, and hands whatever else it is asked on to a headless window's.
/// </remarks>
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
    internal Window NewWindow()
    {
        IWindowImpl platform = DispatchProxy.Create<IWindowImpl, HeadlessButForItsLauncher>();
        HeadlessButForItsLauncher proxy = (HeadlessButForItsLauncher)platform;
        proxy.Headless = PlatformManager.CreateWindow();
        proxy.Launcher = this;
        return new Window(platform);
    }

    /// <summary>A headless window's platform, asked through this for everything but its launcher.</summary>
    /// <remarks>⚠ Not sealed and no less visible than this: <see cref="DispatchProxy"/> derives the proxy from it.</remarks>
    internal class HeadlessButForItsLauncher : DispatchProxy
    {
        internal IWindowImpl? Headless { get; set; }

        internal ILauncher? Launcher { get; set; }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            ArgumentNullException.ThrowIfNull(targetMethod);
            return targetMethod.Name == "TryGetFeature" && args is [Type asked] && asked == typeof(ILauncher)
                ? Launcher
                : targetMethod.Invoke(Headless, args);
        }
    }
}
