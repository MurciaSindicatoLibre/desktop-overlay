using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;

namespace DesktopOverlay.Window;

internal static class Program
{
	[STAThread]
	private static void Main(string[] args)
	{
		if (args.Length != 2 || args[0] != "--profile" || !Path.IsPathFullyQualified(args[1])) return;
		var application = new Application();
		var window = new OverlayWindow(args[1]);
		// EOF also closes the overlay after a crash or forced stop of the owning plugin.
		_ = Task.Run(async () =>
		{
			while (await Console.In.ReadLineAsync() is not null) { }
			await application.Dispatcher.InvokeAsync(application.Shutdown);
		});
		application.Run(window);
	}
}
