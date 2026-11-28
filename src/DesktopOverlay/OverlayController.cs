using System.Diagnostics;

namespace DesktopOverlay;

public sealed class OverlayController : IAsyncDisposable
{
	private readonly SemaphoreSlim _gate = new(1, 1);
	private Process? _child;
	public async Task ExecuteAsync(string operation, CancellationToken cancellationToken)
	{
		await _gate.WaitAsync(cancellationToken);
		try
		{
			if (operation is not ("show" or "hide" or "toggle")) throw new InvalidOperationException("Unknown overlay operation.");
			var running = _child is { HasExited: false };
			if (operation == "hide" || (operation == "toggle" && running))
			{
				await StopChildAsync(cancellationToken);
				return;
			}
			if (running) return;
			_child?.Dispose();
			_child = null;
			var data = Environment.GetEnvironmentVariable("MACRO_DECK_PLUGIN_DATA_DIRECTORY");
			if (string.IsNullOrWhiteSpace(data)) throw new InvalidOperationException("The plugin host did not provide a data directory.");
			var companion = Path.Combine(AppContext.BaseDirectory, "Companion", "DesktopOverlay.Window.exe");
			if (!File.Exists(companion)) throw new FileNotFoundException("The overlay companion is missing.", companion);
			var profile = Path.Combine(data, "overlay", "webview-profile");
			Directory.CreateDirectory(profile);
			var start = new ProcessStartInfo(companion)
			{
				UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true,
				WorkingDirectory = Path.GetDirectoryName(companion)!
			};
			start.ArgumentList.Add("--profile");
			start.ArgumentList.Add(profile);
			foreach (var key in start.Environment.Keys.Where(key => key.StartsWith("MACRO_DECK_PLUGIN_", StringComparison.OrdinalIgnoreCase)).ToArray())
				start.Environment.Remove(key);
			_child = Process.Start(start) ?? throw new IOException("The overlay process could not be started.");
			try
			{
				using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
				timeout.CancelAfter(TimeSpan.FromSeconds(20));
				var ready = await _child.StandardOutput.ReadLineAsync(timeout.Token);
				if (ready != "READY") throw new IOException("The overlay window could not initialize.");
			}
			catch (OperationCanceledException error) when (!cancellationToken.IsCancellationRequested)
			{
				await StopChildAsync(CancellationToken.None);
				throw new IOException("The overlay window did not initialize within 20 seconds.", error);
			}
			catch
			{
				await StopChildAsync(CancellationToken.None);
				throw;
			}
		}
		finally { _gate.Release(); }
	}
	public async Task StopAsync(CancellationToken cancellationToken)
	{
		await _gate.WaitAsync(cancellationToken);
		try { await StopChildAsync(cancellationToken); }
		finally { _gate.Release(); }
	}
	private async Task StopChildAsync(CancellationToken cancellationToken)
	{
		if (_child is null) return;
		try
		{
			if (!_child.HasExited)
			{
				_child.StandardInput.Close();
				using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
				timeout.CancelAfter(TimeSpan.FromSeconds(4));
				try { await _child.WaitForExitAsync(timeout.Token); }
				catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
				{
					_child.Kill(entireProcessTree: true);
					await _child.WaitForExitAsync(cancellationToken);
				}
			}
		}
		finally { if (_child.HasExited) { _child.Dispose(); _child = null; } }
	}
	public async ValueTask DisposeAsync()
	{
		await StopAsync(CancellationToken.None);
		_gate.Dispose();
	}
}
