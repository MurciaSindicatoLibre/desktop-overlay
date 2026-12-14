using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Resources;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;

namespace DesktopOverlay.Window;

[SupportedOSPlatform("windows10.0.19041")]
internal sealed class OverlayWindow
{
	private const string Client = "http://127.0.0.1:8193/";
	private const string OverlayClass = "MacroDeckDesktopOverlay";
	private const string PromptClass = "MacroDeckDesktopOverlayConnection";
	private const int RetryButton = 1;
	private const int CloseButton = 2;
	private const int DefaultGuiFont = 17;
	private static readonly ResourceManager Labels = new("DesktopOverlay.Window.Localization.Labels", typeof(OverlayWindow).Assembly);
	private readonly NativeWindow.WindowProcedure _procedure;
	private readonly nint _handle;
	private readonly string _profile;
	private readonly WindowContext _context;
	private readonly string _title = "Desktop Overlay - " + Label("Title");
	private CoreWebView2Controller? _controller;
	private nint _prompt;
	private bool _browserExited;
	private bool _closed;

	private static string Label(string key) => Labels.GetString(key, CultureInfo.CurrentUICulture) ?? key;

	private OverlayWindow(string profile)
	{
		_profile = profile;
		_procedure = WindowProcedure;
		NativeWindow.Register(OverlayClass, _procedure, 0);
		NativeWindow.Register(PromptClass, _procedure, 6); // COLOR_WINDOW + 1.
		var area = FindWorkArea();
		_handle = NativeWindow.Create(NativeWindow.Topmost | NativeWindow.NoRedirectionBitmap, OverlayClass, _title,
			NativeWindow.Popup | NativeWindow.ClipChildren, area.Left, area.Top, area.Width, area.Height);
		_context = new WindowContext(_handle);
		var margins = new NativeWindow.Margins { Left = -1, Top = -1, Right = -1, Bottom = -1 };
		Marshal.ThrowExceptionForHR(NativeWindow.DwmExtendFrameIntoClientArea(_handle, in margins));
		_ = NativeWindow.ShowWindow(_handle, NativeWindow.ShowWithoutActivation);
	}

	internal static void RunInSta(string profile, Action<CoreWebView2Environment, CoreWebView2, nint, Action>? prepareBrowser = null)
	{
		var thread = new Thread(() =>
		{
			try
			{
				if (NativeWindow.SetThreadDpiAwarenessContext(-4) == 0) throw new Win32Exception();
				new OverlayWindow(profile).Run(prepareBrowser);
			}
			catch (Exception error)
			{
				Console.Error.WriteLine(error);
				Console.WriteLine("FAILED");
			}
		});
		thread.SetApartmentState(ApartmentState.STA);
		thread.Start();
		thread.Join();
	}

	private void Run(Action<CoreWebView2Environment, CoreWebView2, nint, Action>? prepareBrowser)
	{
		SynchronizationContext.SetSynchronizationContext(_context);
		if (prepareBrowser is null) _ = Task.Run(() =>
		{
			try { while (Console.In.ReadLine() is not null) { } }
			catch (IOException error) { Debug.WriteLine(error); }
			finally { RequestClose(); }
		});
		_ = StartBrowserAsync(prepareBrowser);
		int status;
		while ((status = NativeWindow.GetMessage(out var message, 0, 0, 0)) > 0)
		{
			if (_prompt != 0 && NativeWindow.IsDialogMessage(_prompt, ref message)) continue;
			_ = NativeWindow.TranslateMessage(in message);
			_ = NativeWindow.DispatchMessage(in message);
		}
		GC.KeepAlive(_procedure);
		if (status < 0) throw new Win32Exception();
	}

	private async Task StartBrowserAsync(Action<CoreWebView2Environment, CoreWebView2, nint, Action>? prepareBrowser)
	{
		try
		{
			await CreateBrowserAsync(prepareBrowser);
			if (_closed) return;
			_controller!.CoreWebView2.Navigate(Client);
			Console.WriteLine("READY");
			Console.Out.Flush();
		}
		catch (Exception error)
		{
			Console.Error.WriteLine(error);
			Console.WriteLine("FAILED");
			Console.Out.Flush();
			RequestClose();
		}
	}

	private async Task CreateBrowserAsync(Action<CoreWebView2Environment, CoreWebView2, nint, Action>? prepareBrowser = null)
	{
		Directory.CreateDirectory(_profile);
		var environment = await CoreWebView2Environment.CreateAsync(userDataFolder: _profile);
		if (_closed) return;
		var controller = await environment.CreateCoreWebView2ControllerAsync(_handle);
		if (_closed) { controller.Close(); return; }
		_controller = controller;
		controller.DefaultBackgroundColor = Color.Transparent;
		controller.BoundsMode = CoreWebView2BoundsMode.UseRawPixels;
		UpdateBounds();
		controller.IsVisible = _prompt == 0;
		var core = controller.CoreWebView2;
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
				_context.Post(_ => ShowConnectionError(), null);
		};
		core.ProcessFailed += (_, failure) =>
		{
			_browserExited |= failure.ProcessFailedKind == CoreWebView2ProcessFailedKind.BrowserProcessExited;
			_context.Post(_ => ShowConnectionError(), null);
		};
		await core.AddScriptToExecuteOnDocumentCreatedAsync(ClientScript());
		prepareBrowser?.Invoke(environment, core, _handle, RequestClose);
	}

	private static string ClientScript()
	{
		var directory = Path.Combine(AppContext.BaseDirectory, "Window", "Scripts");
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
		return "window.DesktopOverlayLabels = " + labels + ";\n" + File.ReadAllText(Path.Combine(directory, "bridge.js")) + "\n"
			+ File.ReadAllText(Path.Combine(directory, "panel-geometry.js")) + "\n"
			+ File.ReadAllText(Path.Combine(directory, "panel-layouts.js")) + "\n"
			+ File.ReadAllText(Path.Combine(directory, "layout-menu.js")) + "\n"
			+ File.ReadAllText(Path.Combine(directory, "window.js"));
	}

	private void ShowConnectionError()
	{
		if (_closed || _prompt != 0) return;
		try
		{
			if (_controller is not null && !_browserExited) _controller.IsVisible = false;
			if (!NativeWindow.GetWindowRect(_handle, out var area)) throw new Win32Exception();
			var dpi = (int)NativeWindow.GetDpiForWindow(_handle);
			int Scale(int value) => (value * dpi + 48) / 96;
			var width = Math.Min(Scale(424), area.Width);
			var height = Scale(166);
			_prompt = NativeWindow.Create(NativeWindow.Topmost | NativeWindow.ToolWindow | NativeWindow.ControlParent,
				PromptClass, _title, NativeWindow.Popup | NativeWindow.Caption | NativeWindow.SystemMenu,
				area.Left + (area.Width - width) / 2, area.Top + (area.Height - height) / 2, width, height, _handle);
			var text = NativeWindow.Create(0, "STATIC", Label("ConnectionError"), NativeWindow.Child | NativeWindow.Visible,
				Scale(16), Scale(14), Math.Max(1, width - Scale(42)), Scale(68), _prompt);
			_ = NativeWindow.SendMessage(text, NativeWindow.SetFontMessage, NativeWindow.GetStockObject(DefaultGuiFont), 1);
			var retry = CreatePromptButton(Label("Retry"), RetryButton, Scale(16), Scale(86), Scale(110), Scale(30), NativeWindow.DefaultPushButton);
			CreatePromptButton(Label("Close"), CloseButton, Scale(138), Scale(86), Scale(110), Scale(30), 0);
			SetSingleRegion(NativeWindow.CreateRectRgn(0, 0, 0, 0));
			_ = NativeWindow.ShowWindow(_prompt, NativeWindow.Show);
			_ = NativeWindow.SetFocus(retry);
		}
		catch (Exception error)
		{
			Debug.WriteLine(error);
			RequestClose();
		}
	}

	private nint CreatePromptButton(string label, int id, int x, int y, int width, int height, uint style)
	{
		var button = NativeWindow.Create(0, "BUTTON", label, NativeWindow.Child | NativeWindow.Visible | NativeWindow.TabStop | style,
			x, y, width, height, _prompt, id);
		_ = NativeWindow.SendMessage(button, NativeWindow.SetFontMessage, NativeWindow.GetStockObject(DefaultGuiFont), 1);
		return button;
	}

	private async Task RetryConnectionAsync()
	{
		DestroyPrompt();
		try
		{
			if (NativeWindow.SetWindowRgn(_handle, 0, true) == 0) throw new Win32Exception();
			if (_browserExited)
			{
				ReleaseController();
				_browserExited = false;
				await CreateBrowserAsync();
			}
			if (_closed) return;
			var controller = _controller ?? throw new InvalidOperationException("The WebView2 controller is unavailable.");
			controller.IsVisible = true;
			controller.CoreWebView2.Navigate(Client);
		}
		catch (Exception error)
		{
			Debug.WriteLine(error);
			_browserExited = _controller is null || _browserExited;
			ShowConnectionError();
		}
	}

	private void DestroyPrompt()
	{
		var prompt = _prompt;
		_prompt = 0;
		if (prompt != 0) _ = NativeWindow.DestroyWindow(prompt);
	}

	private nint WindowProcedure(nint window, uint message, nint wparam, nint lparam)
	{
		if (window == _prompt && _prompt != 0)
		{
			if (message == NativeWindow.Close || (message == NativeWindow.Command && wparam == CloseButton))
			{
				RequestClose();
				return 0;
			}
			if (message == NativeWindow.Command && wparam == RetryButton)
			{
				_ = RetryConnectionAsync();
				return 0;
			}
		}
		if (window == _handle)
		{
			switch (message)
			{
				case NativeWindow.EraseBackground:
					return 1;
				case NativeWindow.Dispatch:
					_context.Drain();
					return 0;
				case NativeWindow.Close:
					_ = NativeWindow.DestroyWindow(window);
					return 0;
				case NativeWindow.Destroy:
					_closed = true;
					DestroyPrompt();
					ReleaseController();
					NativeWindow.PostQuitMessage(0);
					return 0;
				case NativeWindow.Size:
					UpdateBounds();
					break;
				case NativeWindow.WindowPositionChanged:
					if (!_browserExited) _controller?.NotifyParentWindowPositionChanged();
					break;
				case NativeWindow.SetFocusMessage:
					if (!_browserExited && _prompt == 0) _controller?.MoveFocus(CoreWebView2MoveFocusReason.Programmatic);
					break;
				case NativeWindow.DisplayChange:
					var work = FindWorkArea();
					_ = NativeWindow.SetWindowPos(window, -1, work.Left, work.Top, work.Width, work.Height, NativeWindow.NoActivate);
					break;
			}
		}
		return NativeWindow.DefWindowProc(window, message, wparam, lparam);
	}

	private void RequestClose() => _ = NativeWindow.PostMessage(_handle, NativeWindow.Close, 0, 0);

	private void ReleaseController()
	{
		var controller = _controller;
		_controller = null;
		try { controller?.Close(); }
		catch (COMException error) { Debug.WriteLine(error); }
	}

	private void UpdateBounds()
	{
		if (!_browserExited && _controller is not null && NativeWindow.GetClientRect(_handle, out var rect))
			_controller.Bounds = new Rectangle(0, 0, rect.Width, rect.Height);
	}

	private static NativeWindow.Rect FindWorkArea()
	{
		var displays = new List<NativeWindow.MonitorInfo>();
		_ = NativeWindow.EnumDisplayMonitors(0, 0, (monitor, _, _, _) =>
		{
			var info = new NativeWindow.MonitorInfo { Size = (uint)Marshal.SizeOf<NativeWindow.MonitorInfo>() };
			if (NativeWindow.GetMonitorInfo(monitor, ref info)) displays.Add(info);
			return true;
		}, 0);
		if (displays.Count == 0) throw new InvalidOperationException("Windows reported no display.");
		return displays.OrderBy(display => display.Bounds switch
		{
			{ Width: 1080, Height: 1920 } => 0,
			{ Width: var width, Height: var height } when height > width => 1,
			_ when (display.Flags & 1) != 0 => 2,
			_ => 3,
		}).First().Work;
	}

	private static bool IsLocalClient(string address) => Uri.TryCreate(address, UriKind.Absolute, out var uri)
		&& uri.Scheme == "http" && uri.Host == "127.0.0.1" && uri.Port == 8193;

	private void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs args)
	{
		if (_prompt != 0 || !IsLocalClient(args.Source)) return;
		try
		{
			using var document = JsonDocument.Parse(args.WebMessageAsJson);
			var root = document.RootElement;
			switch (root.GetProperty("command").GetString())
			{
				case "close":
					RequestClose();
					break;
				case "set_input_regions":
					ApplyRegions(root.GetProperty("payload"));
					break;
			}
		}
		catch (Exception error) when (error is JsonException or InvalidOperationException or KeyNotFoundException or ArgumentException)
		{
			Debug.WriteLine(error);
		}
	}

	private void SetSingleRegion(nint region)
	{
		if (region != 0 && NativeWindow.SetWindowRgn(_handle, region, true) == 0)
			_ = NativeWindow.DeleteObject(region);
	}

	private void ApplyRegions(JsonElement payload)
	{
		var regions = payload.GetProperty("regions");
		if (regions.ValueKind == JsonValueKind.Null)
		{
			if (NativeWindow.SetWindowRgn(_handle, IntPtr.Zero, true) == 0) System.Diagnostics.Debug.WriteLine("Could not restore input region.");
			return;
		}
		var viewport = payload.GetProperty("viewport").EnumerateArray().Select(v => v.GetDouble()).ToArray();
		if (viewport.Length != 2 || viewport.Any(v => !double.IsFinite(v) || v <= 0) || regions.GetArrayLength() > 512) return;
		if (!NativeWindow.GetClientRect(_handle, out var rect)) return;
		var sx = rect.Right / viewport[0]; var sy = rect.Bottom / viewport[1];
		var combined = NativeWindow.CreateRectRgn(0, 0, 0, 0);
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
				var tile = NativeWindow.CreateRectRgn(left, top, right, bottom);
				if (tile == IntPtr.Zero) return;
				try { if (NativeWindow.CombineRgn(combined, combined, tile, 2) == 0) return; }
				finally { NativeWindow.DeleteObject(tile); }
			}
			if (NativeWindow.SetWindowRgn(_handle, combined, true) != 0) combined = IntPtr.Zero;
		}
		finally { if (combined != IntPtr.Zero) NativeWindow.DeleteObject(combined); }
	}
	// WebView2 callbacks and continuations must run on the window's message-pump thread.
	private sealed class WindowContext(nint window) : SynchronizationContext
	{
		private readonly ConcurrentQueue<(SendOrPostCallback Callback, object? State)> _queue = new();

		public override void Post(SendOrPostCallback callback, object? state)
		{
			_queue.Enqueue((callback, state));
			_ = NativeWindow.PostMessage(window, NativeWindow.Dispatch, 0, 0);
		}

		internal void Drain()
		{
			while (_queue.TryDequeue(out var item)) item.Callback(item.State);
		}
	}
}
