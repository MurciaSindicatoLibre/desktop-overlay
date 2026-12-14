using System.Runtime.InteropServices;
using System.ComponentModel;

namespace DesktopOverlay.Window;

internal static class NativeWindow
{
	internal const uint Popup = 0x80000000;
	internal const uint Caption = 0x00C00000;
	internal const uint SystemMenu = 0x00080000;
	internal const uint ClipChildren = 0x02000000;
	internal const uint Child = 0x40000000;
	internal const uint Visible = 0x10000000;
	internal const uint TabStop = 0x00010000;
	internal const uint DefaultPushButton = 1;
	internal const uint Topmost = 8;
	internal const uint ToolWindow = 0x80;
	internal const uint ControlParent = 0x10000;
	internal const uint NoRedirectionBitmap = 0x00200000;
	internal const uint NoActivate = 0x10;
	internal const int ShowWithoutActivation = 4;
	internal const int Show = 5;
	internal const uint Destroy = 0x0002;
	internal const uint Size = 0x0005;
	internal const uint SetFocusMessage = 0x0007;
	internal const uint Close = 0x0010;
	internal const uint EraseBackground = 0x0014;
	internal const uint WindowPositionChanged = 0x0047;
	internal const uint DisplayChange = 0x007E;
	internal const uint SetFontMessage = 0x0030;
	internal const uint Command = 0x0111;
	internal const uint Dispatch = 0x8001;

	internal delegate nint WindowProcedure(nint window, uint message, nint wparam, nint lparam);
	[return: MarshalAs(UnmanagedType.Bool)]
	internal delegate bool MonitorCallback(nint monitor, nint dc, nint rectangle, nint data);

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	internal struct WindowClass
	{
		internal uint Size, Style;
		internal WindowProcedure Procedure;
		internal int ClassExtra, WindowExtra;
		internal nint Instance, Icon, Cursor, Background;
		internal string? Menu;
		internal string Name;
		internal nint SmallIcon;
	}

	[StructLayout(LayoutKind.Sequential)]
	internal struct Rect
	{
		internal int Left, Top, Right, Bottom;
		internal readonly int Width => Right - Left;
		internal readonly int Height => Bottom - Top;
	}

	[StructLayout(LayoutKind.Sequential)]
	internal struct MonitorInfo
	{
		internal uint Size;
		internal Rect Bounds, Work;
		internal uint Flags;
	}

	[StructLayout(LayoutKind.Sequential)]
	internal struct Margins { internal int Left, Right, Top, Bottom; }

	[StructLayout(LayoutKind.Sequential)]
	internal struct Message
	{
		internal nint Window;
		internal uint Id;
		internal nint WParam, LParam;
		internal uint Time;
		internal int X, Y;
		internal uint Private;
	}

	internal static void Register(string name, WindowProcedure procedure, nint background)
	{
		var definition = new WindowClass
		{
			Size = (uint)Marshal.SizeOf<WindowClass>(),
			Instance = GetModuleHandle(null),
			Procedure = procedure,
			Cursor = LoadCursor(0, 32512),
			Background = background,
			Name = name,
		};
		if (RegisterClassEx(ref definition) == 0) throw new Win32Exception();
	}

	internal static nint Create(uint extendedStyle, string className, string title, uint style, int x, int y, int width, int height, nint parent = 0, nint id = 0)
	{
		var handle = CreateWindowEx(extendedStyle, className, title, style, x, y, width, height, parent, id, GetModuleHandle(null), 0);
		if (handle == 0) throw new Win32Exception();
		return handle;
	}

	[DllImport("kernel32.dll", EntryPoint = "GetModuleHandleW", CharSet = CharSet.Unicode)] private static extern nint GetModuleHandle(string? name);
	[DllImport("user32.dll", EntryPoint = "RegisterClassExW", CharSet = CharSet.Unicode, SetLastError = true)] private static extern ushort RegisterClassEx(ref WindowClass windowClass);
	[DllImport("user32.dll", EntryPoint = "CreateWindowExW", CharSet = CharSet.Unicode, SetLastError = true)] private static extern nint CreateWindowEx(uint extendedStyle, string className, string name, uint style, int x, int y, int width, int height, nint parent, nint menu, nint instance, nint parameter);
	[DllImport("user32.dll", EntryPoint = "LoadCursorW")] private static extern nint LoadCursor(nint instance, nint name);
	[DllImport("user32.dll", EntryPoint = "DefWindowProcW")] internal static extern nint DefWindowProc(nint window, uint message, nint wparam, nint lparam);
	[DllImport("user32.dll", EntryPoint = "GetMessageW", SetLastError = true)] internal static extern int GetMessage(out Message message, nint window, uint min, uint max);
	[DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] internal static extern bool TranslateMessage(in Message message);
	[DllImport("user32.dll", EntryPoint = "DispatchMessageW")] internal static extern nint DispatchMessage(in Message message);
	[DllImport("user32.dll", EntryPoint = "IsDialogMessageW")] [return: MarshalAs(UnmanagedType.Bool)] internal static extern bool IsDialogMessage(nint dialog, ref Message message);
	[DllImport("user32.dll", EntryPoint = "PostMessageW")] [return: MarshalAs(UnmanagedType.Bool)] internal static extern bool PostMessage(nint window, uint message, nint wparam, nint lparam);
	[DllImport("user32.dll", EntryPoint = "SendMessageW")] internal static extern nint SendMessage(nint window, uint message, nint wparam, nint lparam);
	[DllImport("user32.dll")] internal static extern void PostQuitMessage(int exitCode);
	[DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] internal static extern bool DestroyWindow(nint window);
	[DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] internal static extern bool ShowWindow(nint window, int command);
	[DllImport("user32.dll")] internal static extern nint SetFocus(nint window);
	[DllImport("user32.dll")] internal static extern nint SetThreadDpiAwarenessContext(nint context);
	[DllImport("user32.dll")] internal static extern uint GetDpiForWindow(nint window);
	[DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] internal static extern bool EnumDisplayMonitors(nint dc, nint clip, MonitorCallback callback, nint data);
	[DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")] [return: MarshalAs(UnmanagedType.Bool)] internal static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);
	[DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] internal static extern bool GetWindowRect(nint window, out Rect rect);
	[DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] internal static extern bool GetClientRect(nint window, out Rect rect);
	[DllImport("user32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] internal static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
	[DllImport("user32.dll")] internal static extern int SetWindowRgn(nint window, nint region, [MarshalAs(UnmanagedType.Bool)] bool redraw);
	[DllImport("dwmapi.dll")] internal static extern int DwmExtendFrameIntoClientArea(nint window, in Margins margins);
	[DllImport("gdi32.dll")] internal static extern nint CreateRectRgn(int left, int top, int right, int bottom);
	[DllImport("gdi32.dll")] internal static extern int CombineRgn(nint destination, nint source1, nint source2, int mode);
	[DllImport("gdi32.dll")] [return: MarshalAs(UnmanagedType.Bool)] internal static extern bool DeleteObject(nint handle);
	[DllImport("gdi32.dll")] internal static extern nint GetStockObject(int index);
}
