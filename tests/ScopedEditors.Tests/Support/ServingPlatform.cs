using System.Reflection;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Platform;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests;

/// <summary>
/// A headless window's platform that answers with a service of the test's own where the window asks for one of its type,
/// and hands whatever else it is asked on to a headless window's.
/// </summary>
/// <remarks>
/// <para>
/// A window asks its platform for its launcher and for its clipboard. The headless platform has none of the first, and of
/// the second one that takes all it is handed.
/// </para>
/// <para>
/// ⚠ Not sealed and no less visible than this: <see cref="DispatchProxy"/> derives the proxy from it. The headless
/// platform's own pointer and key methods refuse a window of this one, whose platform is no headless window to them, so a
/// test raises such an event itself.
/// </para>
/// </remarks>
internal class ServingPlatform : DispatchProxy
{
    private IWindowImpl? _headless;
    private (Type Type, object Service) _own;

    /// <summary>A window that finds <paramref name="service"/> where it asks for a <typeparamref name="TService"/>.</summary>
    internal static Window NewWindow<TService>(TService service) where TService : class
    {
        IWindowImpl platform = Create<IWindowImpl, ServingPlatform>();
        ServingPlatform proxy = (ServingPlatform)platform;
        proxy._headless = PlatformManager.CreateWindow();
        proxy._own = (typeof(TService), service);
        return new Window(platform);
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        ArgumentNullException.ThrowIfNull(targetMethod);
        return targetMethod.Name == "TryGetFeature" && args is [Type asked] && asked == _own.Type
            ? _own.Service
            : targetMethod.Invoke(_headless, args);
    }
}
