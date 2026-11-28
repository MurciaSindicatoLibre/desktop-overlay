using MacroDeck.Localization;
using MacroDeck.Sdk;
using MacroDeck.Sdk.Actions;
using Serilog;

namespace DesktopOverlay;

internal sealed class OverlayAction(OverlayController controller, string operation) : IActionDefinition
{
	public string Id => operation;
	public LocalizedText Name => operation switch
	{
		"show" => Strings.Actions.Show.Name(), "hide" => Strings.Actions.Hide.Name(), _ => Strings.Actions.Toggle.Name()
	};
	public LocalizedText Description => Strings.Widget.Description();
	public IReadOnlyList<ActionParameter> Parameters => [];
	public MacroDeckPlatform Platforms => MacroDeckPlatform.Windows;
	public IActionExecutor CreateExecutor() => new Executor(controller, operation);
	private sealed class Executor(OverlayController controller, string operation) : IActionExecutor
	{
		public async Task<ActionResult> ExecuteAsync(ActionExecutionContext context)
		{
			try
			{
				await controller.ExecuteAsync(operation, context.CancellationToken);
				return ActionResult.Success();
			}
			catch (OperationCanceledException) { throw; }
			catch (Exception error) when (error is IOException or InvalidOperationException or System.ComponentModel.Win32Exception)
			{
				Log.Warning(error, "Desktop overlay operation {Operation} failed", operation);
				return ActionResult.Failed(ActionErrorCodes.ProviderError, Strings.Errors.Launch());
			}
		}
	}
}
