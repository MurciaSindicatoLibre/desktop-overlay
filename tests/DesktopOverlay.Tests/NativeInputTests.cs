using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using System.Text.Json;
using DesktopOverlay.Window;
using Microsoft.Web.WebView2.Core;
using NUnit.Framework;

namespace DesktopOverlay.Tests;

[TestFixture, NonParallelizable, Platform("Win")]
[SupportedOSPlatform("windows10.0.19041")]
public sealed class NativeInputTests
{
	private const string FixturePage = """
		<!doctype html><meta charset="utf-8"><title>Desktop Overlay touch fixture</title>
		<style>
		  body { margin: 0; background: #e2d7ff; }
		  .deck-grid { display: grid; position: absolute; top: 160px; left: 100px;
		    grid-template-columns: repeat(3, 110px); gap: 22px; background: #e2d7ff; }
		  .deck-grid-tile, .deck-grid-cell { width: 110px; height: 110px; }
		  .deck-grid-tile { touch-action: none; background: #223355; color: white; }
		</style>
		<main class="wc-deck"><div class="deck-grid">
		  <button id="sample" class="deck-grid-tile">Test counter</button>
		  <div class="deck-grid-cell"></div>
		  <button class="deck-grid-tile">Second widget</button>
		</div></main>
		<script>
		  document.querySelector('#sample').addEventListener('click', () => {
		    const state = document.documentElement.dataset;
		    state.clicks = Number(state.clicks || 0) + 1;
		  });
		</script>
		""";

	[Test]
	public async Task Win32_webview_handles_touch_reveal_widget_move_resize_and_native_gaps()
	{
		var profile = Path.Combine(TestContext.CurrentContext.WorkDirectory, "native-touch-fixture", Guid.NewGuid().ToString("N"));
		var result = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(25));
		var worker = Task.Run(() => OverlayWindow.RunInSta(profile, (environment, browser, hwnd, close) =>
		{
			_ = timeout.Token.Register(close);
			browser.AddWebResourceRequestedFilter("http://127.0.0.1:8193/*", CoreWebView2WebResourceContext.All,
				CoreWebView2WebResourceRequestSourceKinds.All);
			browser.WebResourceRequested += (_, request) =>
			{
				var content = request.ResourceContext == CoreWebView2WebResourceContext.Document ? FixturePage : "";
				request.Response = environment.CreateWebResourceResponse(new MemoryStream(Encoding.UTF8.GetBytes(content)),
					200, "OK", "Content-Type: text/html; charset=utf-8");
			};
			browser.NavigationCompleted += async (_, navigation) =>
			{
				try
				{
					Assert.That(navigation.IsSuccess, Is.True);
					await CheckTouchAsync(browser, hwnd);
					result.TrySetResult();
				}
				catch (Exception error) { result.TrySetException(error); }
				finally { close(); }
			};
		}));
		try
		{
			await Task.WhenAny(worker, result.Task).WaitAsync(timeout.Token);
			Assert.That(result.Task.IsCompleted, Is.True, "The touch fixture did not finish loading.");
			await result.Task;
		}
		finally
		{
			await timeout.CancelAsync();
			await worker.WaitAsync(TimeSpan.FromSeconds(5));
		}
	}

	private static async Task CheckTouchAsync(CoreWebView2 browser, nint hwnd)
	{
		var before = await WaitFor(browser, state => state.Ready && HasWidgetAndGap(hwnd, state));
		Assert.That(before.Background, Is.EqualTo("rgba(0, 0, 0, 0)"));
		Assert.That(before.ControlsVisible, Is.False);

		await Tap(browser, before.Move);
		var revealed = await WaitFor(browser, state => state.ControlsVisible);
		Assert.That(revealed.Widget, Is.EqualTo(before.Widget));

		await Tap(browser, revealed.Widget);
		var tapped = await WaitFor(browser, state => state.Clicks == 1);

		await Drag(browser, tapped.Move, 70, 90);
		var moved = await WaitFor(browser, state => state.Widget.Left >= before.Widget.Left + 60 && state.Widget.Top >= before.Widget.Top + 80);
		Assert.That(moved.Widget.Width, Is.EqualTo(before.Widget.Width).Within(1));

		await Drag(browser, moved.Resize, 45, 28);
		var resized = await WaitFor(browser, state => state.Widget.Width >= moved.Widget.Width + 10 && HasWidgetAndGap(hwnd, state));
		Assert.That(resized.Clicks, Is.EqualTo(1));
		Assert.That(resized.ControlsVisible, Is.True);
	}

	private static async Task<PanelState> WaitFor(CoreWebView2 browser, Predicate<PanelState> matches)
	{
		for (var attempt = 0; attempt < 75; attempt++)
		{
			var value = await browser.ExecuteScriptAsync("""
				(() => {
				  const box = e => { const {left, top, width, height} = e.getBoundingClientRect();
				    return {Left: left, Top: top, Width: width, Height: height}; };
				  const move = document.querySelector('.md-proto-move'), resize = document.querySelector('.md-proto-resize');
				  const tile = document.querySelector('#sample');
				  if (!move || !resize || !tile) return null;
				  return {Ready: true, Move: box(move), Resize: box(resize), Widget: box(tile),
				    Width: innerWidth, Height: innerHeight, Background: getComputedStyle(document.body).backgroundColor,
				    ControlsVisible: document.documentElement.classList.contains('md-proto-controls-visible'),
				    Clicks: Number(document.documentElement.dataset.clicks || 0)};
				})()
				""");
			var state = JsonSerializer.Deserialize<PanelState>(value);
			if (state is not null && matches(state)) return state;
			await Task.Delay(32);
		}
		throw new AssertionException("The WebView2 touch fixture did not reach the expected state.");
	}

	private static async Task Tap(CoreWebView2 browser, Box box)
	{
		await Touch(browser, "touchStart", box.CenterX, box.CenterY);
		await Touch(browser, "touchEnd");
	}

	private static async Task Drag(CoreWebView2 browser, Box box, double dx, double dy)
	{
		await Touch(browser, "touchStart", box.CenterX, box.CenterY);
		await Touch(browser, "touchMove", box.CenterX + dx * .5, box.CenterY + dy * .5);
		await Touch(browser, "touchMove", box.CenterX + dx, box.CenterY + dy);
		await Touch(browser, "touchEnd");
	}

	private static Task<string> Touch(CoreWebView2 browser, string type, double x = 0, double y = 0)
	{
		var points = type == "touchEnd" ? [] : new[] { new { x, y, id = 1 } };
		return browser.CallDevToolsProtocolMethodAsync("Input.dispatchTouchEvent", JsonSerializer.Serialize(new { type, touchPoints = points }));
	}

	private static bool HasWidgetAndGap(nint hwnd, PanelState state)
	{
		if (!NativeWindow.GetClientRect(hwnd, out var viewport)) return false;
		var region = NativeWindow.CreateRectRgn(0, 0, 0, 0);
		if (region == 0) return false;
		var x = viewport.Width / state.Width;
		var y = (int)(state.Widget.CenterY * viewport.Height / state.Height);
		try
		{
			return GetWindowRgn(hwnd, region) != 0
				&& PtInRegion(region, (int)(state.Widget.CenterX * x), y)
				&& !PtInRegion(region, (int)((state.Widget.Left + state.Widget.Width * 1.24) * x), y);
		}
		finally { _ = NativeWindow.DeleteObject(region); }
	}

	[DllImport("user32.dll")] private static extern int GetWindowRgn(nint window, nint region);
	[DllImport("gdi32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool PtInRegion(nint region, int x, int y);

	private sealed record PanelState(bool Ready, Box Move, Box Resize, Box Widget, double Width, double Height, string Background, bool ControlsVisible, int Clicks);
	private sealed record Box(double Left, double Top, double Width, double Height)
	{
		public double CenterX => Left + Width / 2;
		public double CenterY => Top + Height / 2;
	}
}
