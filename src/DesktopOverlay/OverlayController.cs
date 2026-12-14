using System.Diagnostics;
using System.Runtime.InteropServices;

namespace DesktopOverlay;

public sealed class OverlayController : IAsyncDisposable
{
	internal const string WindowCommand = "--overlay-window";
	private readonly SemaphoreSlim _gate = new(1, 1);
	private Process? _child;
	internal int? ChildProcessId => _child is { HasExited: false } child ? child.Id : null;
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
			var dotnet = FindDotnetHost();
			var entrypoint = typeof(OverlayController).Assembly.Location;
			var profile = Path.Combine(data, "overlay", "webview-profile");
			Directory.CreateDirectory(profile);
			var start = new ProcessStartInfo(dotnet)
			{
				UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true,
				WorkingDirectory = Path.GetDirectoryName(entrypoint)!
			};
			// Store releases run this same assembly on the dotnet host selected by Macro Deck.
			start.ArgumentList.Add(entrypoint);
			start.ArgumentList.Add(WindowCommand);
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
	private static string FindDotnetHost()
	{
		var process = Environment.ProcessPath;
		if (string.Equals(Path.GetFileName(process), "dotnet.exe", StringComparison.OrdinalIgnoreCase)) return process!;

		// Also support a framework-dependent app host, such as the SDK's test runner.
		var localHost = Path.GetFullPath(Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", "..", "dotnet.exe"));
		return File.Exists(localHost) ? localHost : throw new FileNotFoundException("The current .NET installation does not provide dotnet.exe.", localHost);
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
