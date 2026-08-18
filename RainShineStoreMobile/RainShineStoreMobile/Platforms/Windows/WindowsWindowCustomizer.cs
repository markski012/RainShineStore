using Microsoft.UI.Xaml.Media;
using Windows.Graphics;

namespace RainShineStoreMobile.Platforms.Windows;

/// <summary>
/// Applies desktop-appropriate window chrome to the Windows (WinUI) head: a
/// sensible default/minimum size instead of the OS default, and a Mica system
/// backdrop so the app reads as a native, modern Windows app rather than a
/// ported mobile screen. Hooked from the shared <see cref="RainShineStoreMobile.App"/>
/// via its <c>Window.HandlerChanged</c> event (see App.xaml.cs), so it never
/// runs on the mobile heads.
/// </summary>
internal static class WindowsWindowCustomizer
{
    private const int DefaultWidth = 1280;
    private const int DefaultHeight = 832;
    private const int MinimumWidth = 900;
    private const int MinimumHeight = 600;

    public static void Apply(Microsoft.Maui.Controls.Window mauiWindow)
    {
        // Cross-platform Window sizing hints - honored on Windows/MacCatalyst,
        // ignored on mobile, so this alone is enough for most cases. The Mica
        // backdrop below needs the native WinUI window, which is only available
        // once the handler has been created.
        mauiWindow.MinimumWidth = MinimumWidth;
        mauiWindow.MinimumHeight = MinimumHeight;
        mauiWindow.Width = DefaultWidth;
        mauiWindow.Height = DefaultHeight;

        mauiWindow.HandlerChanged += (_, _) =>
        {
            if (mauiWindow.Handler?.PlatformView is not Microsoft.UI.Xaml.Window nativeWindow)
            {
                return;
            }

            // Mica gracefully no-ops on OS versions/devices that don't support it.
            nativeWindow.SystemBackdrop = new MicaBackdrop { Kind = Microsoft.UI.Composition.SystemBackdrops.MicaKind.BaseAlt };

            try
            {
                nativeWindow.AppWindow.Resize(new SizeInt32(DefaultWidth, DefaultHeight));
            }
            catch (Exception)
            {
                // AppWindow sizing is a cosmetic nicety - never block startup on it
                // (e.g. unsupported in some hosting/CI scenarios).
            }
        };
    }
}
