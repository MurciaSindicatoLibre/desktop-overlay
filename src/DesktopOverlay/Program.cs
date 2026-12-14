using MacroDeck.Plugin.Hosting;
using MacroDeck.Plugin.Serilog;
using DesktopOverlay;
using DesktopOverlay.Window;
using Microsoft.Extensions.DependencyInjection;

if (args is [OverlayController.WindowCommand, var profile])
{
	if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041) && Path.IsPathFullyQualified(profile))
		OverlayWindow.RunInSta(profile);
	else
		Console.WriteLine("FAILED");
	return;
}

// Identity, description and icon are not set here: they come from manifest.json at the content root.
// Strings is generated from Localization/*.resx, so UseLocalization is what makes every LocalizedString
// below resolve in the user's language rather than falling back to its key.
var builder = MacroDeckPlugin.CreatePlugin(args)
	.UseMacroDeckLogging()
	.UseLocalization(Strings.LocalizationCatalog)
	.RegisterIntegration<PluginIntegration>();
builder.Services.AddSingleton<OverlayController>();
var plugin = builder.Build();

await plugin.RunAsync();
