using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Resources;
using System.Globalization;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace DesktopOverlay.Window;

internal sealed class OverlayWindow : System.Windows.Window, IDisposable
{
	private const string Client = "http://127.0.0.1:8193/";
	private readonly WebView2 _browser = new() { DefaultBackgroundColor = System.Drawing.Color.Transparent };
	private readonly Grid _surface = new();
	private readonly Border _connectionPanel;
	private readonly string _profile;
	private bool _showingError;
	private static readonly ResourceManager Labels = new("DesktopOverlay.Window.Localization.Labels", typeof(OverlayWindow).Assembly);
	private static string Label(string key) => Labels.GetString(key, CultureInfo.CurrentUICulture) ?? key;
	public OverlayWindow(string profile)
	{
		_profile = profile;
		Title = "Desktop Overlay - " + Label("Title");
		WindowStyle = WindowStyle.None;
		ResizeMode = ResizeMode.NoResize;
		AllowsTransparency = false;
		Background = Brushes.Transparent;
		Topmost = true;
		Width = 500; Height = 900;
		_connectionPanel = CreateConnectionPanel();
		_surface.Children.Add(_browser);
		_surface.Children.Add(_connectionPanel);
		_surface.SizeChanged += (_, _) => UpdateConnectionRegion();
		Content = _surface;
		SourceInitialized += (_, _) => { EnableDirectSurface(); PlaceOnMonitor(); };
		Loaded += InitializeBrowser;
		Closed += (_, _) => Dispose();
	}
	private async void InitializeBrowser(object sender, RoutedEventArgs args)
	{
		try
		{
			Directory.CreateDirectory(_profile);
			var environment = await CoreWebView2Environment.CreateAsync(userDataFolder: _profile);
			await _browser.EnsureCoreWebView2Async(environment);
			var core = _browser.CoreWebView2;
			core.Settings.AreDevToolsEnabled = false;
			core.Settings.AreDefaultContextMenusEnabled = false;
			core.Settings.IsStatusBarEnabled = false;
			core.NavigationStarting += (_, navigation) =>
			{
				if (!IsLocalClient(navigation.Uri)) navigation.Cancel = true;
			};
			core.NewWindowRequested += (_, request) => request.Handled = true;
			core.PermissionRequested += (_, request) => request.State = CoreWebView2PermissionState.Deny;
			core.DownloadStarting += (_, download) => download.Cancel = true;
			core.WebMessageReceived += OnWebMessage;
			core.NavigationCompleted += (_, navigation) =>
			{
				if (!navigation.IsSuccess && navigation.WebErrorStatus != CoreWebView2WebErrorStatus.OperationCanceled)
					ShowConnectionError();
			};
			core.ProcessFailed += (_, _) => ShowConnectionError();
			var directory = Path.Combine(AppContext.BaseDirectory, "Scripts");
			var labels = JsonSerializer.Serialize(new
			{
				move = Label("Move"), moveLabel = Label("MoveLabel"), close = Label("Close"), resize = Label("Resize"), error = Label("Error"),
				layouts = Label("Layouts"), lockPlacement = Label("LockPlacement"), lockHint = Label("LockHint"),
				lockedMove = Label("LockedMove"), placementLocked = Label("PlacementLocked"), placementUnlocked = Label("PlacementUnlocked"),
				layoutName = Label("LayoutName"), saveLayout = Label("SaveLayout"), noLayouts = Label("NoLayouts"),
				useLayout = Label("UseLayout"), updateLayout = Label("UpdateLayout"), removeLayout = Label("RemoveLayout"),
				confirmUpdate = Label("ConfirmUpdate"), confirmRemove = Label("ConfirmRemove"), cancel = Label("Cancel"),
				confirmLayoutChange = Label("ConfirmLayoutChange"), layoutSaved = Label("LayoutSaved"), layoutUpdated = Label("LayoutUpdated"),
				layoutRemoved = Label("LayoutRemoved"), layoutNameError = Label("LayoutNameError"), layoutDuplicate = Label("LayoutDuplicate"),
				layoutLimit = Label("LayoutLimit"), layoutStorageError = Label("LayoutStorageError"), layoutMissing = Label("LayoutMissing")
			});
			var script = "window.DesktopOverlayLabels = " + labels + ";\n" + File.ReadAllText(Path.Combine(directory, "bridge.js")) + "\n"
				+ File.ReadAllText(Path.Combine(directory, "panel-geometry.js")) + "\n"
				+ File.ReadAllText(Path.Combine(directory, "panel-layouts.js")) + "\n"
				+ File.ReadAllText(Path.Combine(directory, "layout-menu.js")) + "\n"
				+ File.ReadAllText(Path.Combine(directory, "window.js"));
			await core.AddScriptToExecuteOnDocumentCreatedAsync(script);
			core.Navigate(Client);
			Console.Out.WriteLine("READY");
			Console.Out.Flush();
		}
		catch (Exception error)
		{
			System.Diagnostics.Debug.WriteLine(error);
			Console.Out.WriteLine("FAILED");
			Console.Out.Flush();
			Close();
		}
	}
	private Border CreateConnectionPanel()
	{
		var text = new TextBlock { Text = Label("ConnectionError"), TextWrapping = TextWrapping.Wrap, Foreground = Brushes.White };
		var buttons = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
		var retry = new Button { Content = Label("Retry"), Padding = new Thickness(12, 8, 12, 8), Margin = new Thickness(0, 0, 8, 0) };
		var close = new Button { Content = Label("Close"), Padding = new Thickness(12, 8, 12, 8) };
		retry.Click += (_, _) => RetryConnection();
		close.Click += (_, _) => Close();
		buttons.Children.Add(retry);
		buttons.Children.Add(close);
		var layout = new StackPanel();
		layout.Children.Add(text);
		layout.Children.Add(buttons);
		return new Border
		{
			Child = layout, MaxWidth = 420, Margin = new Thickness(16), Padding = new Thickness(24),
			CornerRadius = new CornerRadius(12), Background = new SolidColorBrush(Color.FromRgb(24, 50, 68)),
			HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
			Visibility = Visibility.Collapsed,
		};
	}
	private void ShowConnectionError()
	{
		_showingError = true;
		_browser.Visibility = Visibility.Hidden;
		_connectionPanel.Visibility = Visibility.Visible;
		_surface.UpdateLayout();
		UpdateConnectionRegion();
	}
	private void UpdateConnectionRegion()
	{
		if (!_showingError || _connectionPanel.ActualWidth <= 0 || _connectionPanel.ActualHeight <= 0) return;
		var origin = _surface.PointToScreen(new Point());
		var start = _connectionPanel.PointToScreen(new Point()) - origin;
		var end = _connectionPanel.PointToScreen(new Point(_connectionPanel.ActualWidth, _connectionPanel.ActualHeight)) - origin;
		var region = Native.CreateRectRgn((int)Math.Floor(start.X), (int)Math.Floor(start.Y), (int)Math.Ceiling(end.X), (int)Math.Ceiling(end.Y));
		if (region != IntPtr.Zero && Native.SetWindowRgn(new WindowInteropHelper(this).Handle, region, true) == 0)
			Native.DeleteObject(region);
	}
	private void RetryConnection()
	{
		if (Native.SetWindowRgn(new WindowInteropHelper(this).Handle, IntPtr.Zero, true) == 0)
		{
			System.Diagnostics.Debug.WriteLine("Could not restore the input region for retry.");
			return;
		}
		try
		{
			_showingError = false;
			_connectionPanel.Visibility = Visibility.Collapsed;
			_browser.Visibility = Visibility.Visible;
			_browser.CoreWebView2.Navigate(Client);
		}
		catch (Exception error) when (error is InvalidOperationException or COMException)
		{
			System.Diagnostics.Debug.WriteLine(error);
			ShowConnectionError();
		}
	}
	private void EnableDirectSurface()
	{
		var handle = new WindowInteropHelper(this).Handle;
		var style = Native.GetWindowLongPtr(handle, -20).ToInt64();
		Native.SetWindowLongPtr(handle, -20, new IntPtr(style | 0x00200000));
		var margins = new Native.Margins { Left = -1, Right = -1, Top = -1, Bottom = -1 };
		Marshal.ThrowExceptionForHR(Native.DwmExtendFrameIntoClientArea(handle, ref margins));
		if (HwndSource.FromHwnd(handle).CompositionTarget is { } target) target.BackgroundColor = Colors.Transparent;
	}
	private static bool IsLocalClient(string address) => Uri.TryCreate(address, UriKind.Absolute, out var uri)
		&& uri.Scheme == "http" && uri.Host == "127.0.0.1" && uri.Port == 8193;
	private void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs args)
	{
		if (_showingError || !IsLocalClient(args.Source)) return;
		try
		{
			using var document = JsonDocument.Parse(args.WebMessageAsJson);
			var root = document.RootElement;
			if (root.GetProperty("command").GetString() == "close") { Close(); return; }
			if (root.GetProperty("command").GetString() != "set_input_regions") return;
			ApplyRegions(root.GetProperty("payload"));
		}
		catch (Exception error) when (error is JsonException or InvalidOperationException or System.Collections.Generic.KeyNotFoundException or ArgumentException)
		{
			System.Diagnostics.Debug.WriteLine(error);
		}
	}
	private void ApplyRegions(JsonElement payload)
	{
		var handle = new WindowInteropHelper(this).Handle;
		var regions = payload.GetProperty("regions");
		if (regions.ValueKind == JsonValueKind.Null)
		{
			if (Native.SetWindowRgn(handle, IntPtr.Zero, true) == 0) System.Diagnostics.Debug.WriteLine("Could not restore input region.");
			return;
		}
		var viewport = payload.GetProperty("viewport").EnumerateArray().Select(v => v.GetDouble()).ToArray();
		if (viewport.Length != 2 || viewport.Any(v => !double.IsFinite(v) || v <= 0) || regions.GetArrayLength() > 512) return;
		Native.GetClientRect(handle, out var rect);
		var sx = rect.Right / viewport[0]; var sy = rect.Bottom / viewport[1];
		var combined = Native.CreateRectRgn(0, 0, 0, 0);
		if (combined == IntPtr.Zero) return;
		try
		{
			foreach (var region in regions.EnumerateArray())
			{
				var coordinates = region.EnumerateArray().Select(v => v.GetDouble()).ToArray();
				if (coordinates.Length != 4 || coordinates.Any(v => !double.IsFinite(v))) return;
				var left = (int)Math.Clamp(Math.Floor(coordinates[0] * sx), 0, rect.Right);
				var top = (int)Math.Clamp(Math.Floor(coordinates[1] * sy), 0, rect.Bottom);
				var right = (int)Math.Clamp(Math.Ceiling(coordinates[2] * sx), 0, rect.Right);
				var bottom = (int)Math.Clamp(Math.Ceiling(coordinates[3] * sy), 0, rect.Bottom);
				if (right <= left || bottom <= top) continue;
				var tile = Native.CreateRectRgn(left, top, right, bottom);
				if (tile == IntPtr.Zero) return;
				try { if (Native.CombineRgn(combined, combined, tile, 2) == 0) return; }
				finally { Native.DeleteObject(tile); }
			}
			if (Native.SetWindowRgn(handle, combined, true) != 0) combined = IntPtr.Zero;
		}
		finally { if (combined != IntPtr.Zero) Native.DeleteObject(combined); }
	}
	private void PlaceOnMonitor()
	{
		var monitors = System.Windows.Forms.Screen.AllScreens;
		var target = monitors.FirstOrDefault(m => m.Bounds.Width == 1080 && m.Bounds.Height == 1920)
			?? monitors.FirstOrDefault(m => m.Bounds.Height > m.Bounds.Width) ?? System.Windows.Forms.Screen.PrimaryScreen!;
		var area = target.WorkingArea;
		Native.SetWindowPos(new WindowInteropHelper(this).Handle, new IntPtr(-1), area.X, area.Y, area.Width, area.Height, 0x0010);
	}
	public void Dispose() => _browser.Dispose();
}
internal static class Native
{
	[StructLayout(LayoutKind.Sequential)] internal struct Margins { internal int Left, Right, Top, Bottom; }
	[DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] internal static extern IntPtr GetWindowLongPtr(IntPtr window, int index);
	[DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] internal static extern IntPtr SetWindowLongPtr(IntPtr window, int index, IntPtr value);
	[DllImport("dwmapi.dll")] internal static extern int DwmExtendFrameIntoClientArea(IntPtr window, ref Margins margins);
	[StructLayout(LayoutKind.Sequential)] internal struct Rect { internal int Left, Top, Right, Bottom; }
	[DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] internal static extern bool GetClientRect(IntPtr window, out Rect rect);
	[DllImport("user32.dll")] internal static extern int SetWindowRgn(IntPtr window, IntPtr region, [MarshalAs(UnmanagedType.Bool)] bool redraw);
	[DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] internal static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
	[DllImport("gdi32.dll")] internal static extern IntPtr CreateRectRgn(int left, int top, int right, int bottom);
	[DllImport("gdi32.dll")] internal static extern int CombineRgn(IntPtr destination, IntPtr source1, IntPtr source2, int mode);
	[DllImport("gdi32.dll")] [return: MarshalAs(UnmanagedType.Bool)] internal static extern bool DeleteObject(IntPtr handle);
}
