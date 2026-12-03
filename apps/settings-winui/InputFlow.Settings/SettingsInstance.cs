using System.Diagnostics;
using System.Runtime.InteropServices;

namespace InputFlow_Settings;

internal sealed class SettingsInstance : IDisposable
{
    private const int SwRestore = 9;
    private const uint FlashTaskbar = 2;
    private const string WindowProperty = "InputFlow.Settings.MainWindow.v1";
    private static readonly uint ManagerMessage = RegisterWindowMessage("InputFlow.Settings.OpenManager.v1");
    private static readonly uint LanguageMessage = RegisterWindowMessage("InputFlow.Settings.LanguageChanged.v1");
    private static readonly SubclassProc ActivationProc = HandleActivation;
    private static Action? _activateManager;
    // The Agent reports these early exit codes to the user after a tray launch.
    private const int WindowUnavailable = 10;
    private const int ForegroundDenied = 11;
    private readonly Mutex _mutex;

    private SettingsInstance(Mutex mutex)
    {
        _mutex = mutex;
    }

    public static SettingsInstance? TryAcquire()
    {
        string name = $"Local\\InputFlow.Settings.{Process.GetCurrentProcess().SessionId}";
        var mutex = new Mutex(initiallyOwned: true, name, out bool createdNew);
        if (createdNew)
        {
            return new SettingsInstance(mutex);
        }

        mutex.Dispose();
        return null;
    }

    public static void RegisterWindow(nint window, Action activateManager)
    {
        _activateManager = activateManager;
        if (ManagerMessage == 0 || !SetWindowSubclass(window, ActivationProc, 1, 0))
        {
            Debug.WriteLine("InputFlow could not register the Touchpad Manager activation message.");
        }
        if (!SetProp(window, WindowProperty, 1))
            Trace.WriteLine($"InputFlow could not register the Settings window: {Marshal.GetLastWin32Error()}");
    }

    public static void UnregisterWindow(nint window)
    {
        RemoveProp(window, WindowProperty);
        RemoveWindowSubclass(window, ActivationProc, 1);
        _activateManager = null;
    }

    public static void NotifyTrayLanguage()
    {
        if (LanguageMessage != 0) PostMessage(0xffff, LanguageMessage, 0, 0);
    }

    private static nint HandleActivation(nint window, uint message, nuint wparam, nint lparam, nuint subclass, nuint reference)
    {
        if (message == ManagerMessage)
        {
            _activateManager?.Invoke();
            return 0;
        }
        return DefSubclassProc(window, message, wparam, lparam);
    }

    public static int ActivateExistingWindow(bool openManager)
    {
        nint lastWindow = 0;
        var wait = Stopwatch.StartNew();
        TimeSpan deadline = TimeSpan.FromSeconds(6);
        while (wait.Elapsed < deadline)
        {
            nint window = FindRegisteredWindow();
            if (window != 0)
            {
                if (openManager)
                {
                    // Let the owning Settings process bring the destination
                    // window forward. Activating the main window in this
                    // helper would compete with the Manager's activation.
                    GetWindowThreadProcessId(window, out uint owner);
                    if (owner != 0) AllowSetForegroundWindow(owner);
                    return ManagerMessage != 0 && PostMessage(window, ManagerMessage, 0, 0)
                        ? 0 : WindowUnavailable;
                }
                if (lastWindow == 0)
                    deadline = wait.Elapsed + TimeSpan.FromSeconds(1);
                if (window != lastWindow && IsIconic(window))
                    ShowWindowAsync(window, SwRestore);
                lastWindow = window;
                if (GetForegroundWindow() == window)
                    return 0;
                SetForegroundWindow(window);
            }

            Thread.Sleep(50);
        }

        nint existing = FindRegisteredWindow();
        if (existing == 0)
            return WindowUnavailable;
        if (GetForegroundWindow() == existing)
            return 0;

        var flash = new FlashInfo
        {
            Size = (uint)Marshal.SizeOf<FlashInfo>(),
            Window = existing,
            Flags = FlashTaskbar,
            Count = 3,
        };
        FlashWindowEx(ref flash);
        return ForegroundDenied;
    }

    private static nint FindRegisteredWindow()
    {
        nint found = 0;
        EnumWindows((window, _) =>
        {
            if (GetProp(window, WindowProperty) != 1) return true;
            found = window;
            return false;
        }, 0);
        return found;
    }

    public void Dispose()
    {
        try
        {
            _mutex.ReleaseMutex();
        }
        catch (ApplicationException)
        {
        }

        _mutex.Dispose();
    }

    private delegate bool EnumWindowsCallback(nint window, nint data);
    private delegate nint SubclassProc(nint window, uint message, nuint wparam, nint lparam, nuint subclass, nuint reference);

    [StructLayout(LayoutKind.Sequential)]
    private struct FlashInfo
    {
        public uint Size;
        public nint Window;
        public uint Flags;
        public uint Count;
        public uint Timeout;
    }

    [DllImport("user32.dll", EntryPoint = "SetPropW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetProp(nint window, string name, nint data);

    [DllImport("user32.dll", EntryPoint = "GetPropW", CharSet = CharSet.Unicode)]
    private static extern nint GetProp(nint window, string name);

    [DllImport("user32.dll", EntryPoint = "RemovePropW", CharSet = CharSet.Unicode)]
    private static extern nint RemoveProp(nint window, string name);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(EnumWindowsCallback callback, nint data);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(nint window);

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindowAsync(nint window, int command);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(nint window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool FlashWindowEx(ref FlashInfo info);

    [DllImport("user32.dll", EntryPoint = "RegisterWindowMessageW", CharSet = CharSet.Unicode)]
    private static extern uint RegisterWindowMessage(string name);

    [DllImport("user32.dll", EntryPoint = "PostMessageW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostMessage(nint window, uint message, nuint wparam, nint lparam);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint window, out uint processId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AllowSetForegroundWindow(uint processId);

    [DllImport("comctl32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowSubclass(nint window, SubclassProc callback, nuint id, nuint reference);

    [DllImport("comctl32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RemoveWindowSubclass(nint window, SubclassProc callback, nuint id);

    [DllImport("comctl32.dll")]
    private static extern nint DefSubclassProc(nint window, uint message, nuint wparam, nint lparam);
}
