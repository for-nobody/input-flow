using System.Diagnostics;
using System.Runtime.InteropServices;
using InputFlow.Settings.Core;
using Microsoft.UI.System;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;

namespace InputFlow_Settings;

internal static class WindowBranding
{
    private const int WindowBackgroundColor = 5;

    public static void Attach(Window window, FrameworkElement root, AgentConnectionCoordinator? agent, TitleBar? titleBar = null)
    {
        if (titleBar is not null)
        {
            titleBar.IconSource = new ImageIconSource
            {
                ImageSource = new BitmapImage(new Uri("ms-appx:///Assets/BrandSymbol.png")),
            };
        }
        var icons = new WindowIcons(WinRT.Interop.WindowNative.GetWindowHandle(window));
        AppWindow appWindow = window.AppWindow;
        ThemeSettings themeSettings = ThemeSettings.CreateForWindowId(appWindow.Id);
        void Refresh()
        {
            bool light = themeSettings.HighContrast
                ? IsLightColor(GetSysColor(WindowBackgroundColor))
                : root.ActualTheme == ElementTheme.Light;
            string theme = light ? "light" : "dark";
            string state = IconFor(agent) switch
            {
                InputFlowIcon.Rules => "rules-active",
                InputFlowIcon.Touchpad => "touchpad-active",
                InputFlowIcon.All => "all-active",
                InputFlowIcon.Paused => "paused",
                InputFlowIcon.Warning => "warning",
                _ => "error",
            };
            icons.Set(Path.Combine(AppContext.BaseDirectory, "Assets", "Status", $"{theme}-{state}.ico"));
        }

        var dispatcher = root.DispatcherQueue;
        bool closed = false;
        int queued = 0;
        void Enqueue()
        {
            if (Interlocked.Exchange(ref queued, 1) != 0) return;
            if (!dispatcher.TryEnqueue(() =>
            {
                Interlocked.Exchange(ref queued, 0);
                if (!closed) Refresh();
            }))
            {
                Interlocked.Exchange(ref queued, 0);
            }
        }

        void ThemeChanged(FrameworkElement sender, object args) => Refresh();
        void SystemThemeChanged(ThemeSettings sender, object args) => Enqueue();
        void AuthorityChanged(object? sender, EventArgs args) => Enqueue();
        void ConnectionChanged(object? sender, AgentConnectionSnapshot args) => Enqueue();
        void WindowChanged(AppWindow sender, AppWindowChangedEventArgs args)
        {
            if (args.DidPositionChange || args.DidSizeChange) Enqueue();
        }

        root.ActualThemeChanged += ThemeChanged;
        themeSettings.Changed += SystemThemeChanged;
        appWindow.Changed += WindowChanged;
        if (agent is not null)
        {
            agent.AuthorityChanged += AuthorityChanged;
            agent.ConnectionChanged += ConnectionChanged;
        }
        window.Closed += (_, _) =>
        {
            closed = true;
            root.ActualThemeChanged -= ThemeChanged;
            themeSettings.Changed -= SystemThemeChanged;
            appWindow.Changed -= WindowChanged;
            icons.Dispose();
            if (agent is not null)
            {
                agent.AuthorityChanged -= AuthorityChanged;
                agent.ConnectionChanged -= ConnectionChanged;
            }
        };
        Refresh();
    }

    private static bool IsLightColor(uint color)
    {
        uint red = color & 0xff;
        uint green = (color >> 8) & 0xff;
        uint blue = (color >> 16) & 0xff;
        return 299 * red + 587 * green + 114 * blue >= 128_000;
    }

    [DllImport("user32.dll")] private static extern uint GetSysColor(int index);

    public static InputFlowIcon IconFor(AgentConnectionCoordinator? agent)
    {
        AgentStatus? status = agent?.LatestStatus;
        if (agent?.AgentExitedAbnormally == true || status?.Tray?.Health == "hook_stopped")
        {
            return InputFlowIcon.Error;
        }
        if (agent?.Connection.Kind != AgentConnectionKind.Online)
        {
            return InputFlowIcon.Warning;
        }
        return status?.Tray?.Icon ?? AgentTrayStatus.ResolveIcon(
            agent.LatestConfig?.InputRulesEnabled ?? true,
            agent.LatestConfig?.Touchpad.ExperimentalEnabled == true,
            status?.Suspended == true, "ready");
    }

    private sealed class WindowIcons(nint window) : IDisposable
    {
        private const uint SetIconMessage = 0x0080;
        private const uint ImageIcon = 1;
        private const uint LoadFromFile = 0x0010;
        private const int IconWidth = 11;
        private const int IconHeight = 12;
        private const int SmallIconWidth = 49;
        private const int SmallIconHeight = 50;
        private nint _small;
        private nint _large;
        private (string Path, uint Dpi)? _applied;

        public void Set(string path)
        {
            uint dpi = GetDpiForWindow(window);
            if (dpi == 0 || _applied == (path, dpi)) return;

            nint small = LoadImage(0, path, ImageIcon,
                GetSystemMetricsForDpi(SmallIconWidth, dpi), GetSystemMetricsForDpi(SmallIconHeight, dpi), LoadFromFile);
            nint large = LoadImage(0, path, ImageIcon,
                GetSystemMetricsForDpi(IconWidth, dpi), GetSystemMetricsForDpi(IconHeight, dpi), LoadFromFile);
            if (small == 0 || large == 0)
            {
                int error = Marshal.GetLastWin32Error();
                Release(small);
                Release(large);
                Debug.WriteLine($"InputFlow window icon unavailable ({error}): {path}");
                return;
            }
            SendMessage(window, SetIconMessage, 0, small);
            SendMessage(window, SetIconMessage, 1, large);
            Release(_small);
            Release(_large);
            _small = small;
            _large = large;
            _applied = (path, dpi);
        }

        public void Dispose()
        {
            if (IsWindow(window))
            {
                SendMessage(window, SetIconMessage, 0, 0);
                SendMessage(window, SetIconMessage, 1, 0);
            }
            Release(_small);
            Release(_large);
            _small = _large = 0;
        }

        private static void Release(nint icon)
        {
            if (icon != 0) DestroyIcon(icon);
        }

        [DllImport("user32.dll")] private static extern uint GetDpiForWindow(nint window);
        [DllImport("user32.dll")] private static extern int GetSystemMetricsForDpi(int index, uint dpi);
        [DllImport("user32.dll", EntryPoint = "LoadImageW", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern nint LoadImage(nint module, string name, uint image, int width, int height, uint flags);
        [DllImport("user32.dll", EntryPoint = "SendMessageW")]
        private static extern nint SendMessage(nint window, uint message, nuint wparam, nint lparam);
        [DllImport("user32.dll")] private static extern bool IsWindow(nint window);
        [DllImport("user32.dll")] private static extern bool DestroyIcon(nint icon);
    }
}
