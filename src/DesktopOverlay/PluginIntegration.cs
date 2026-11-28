using MacroDeck.Sdk;
using MacroDeck.Sdk.Actions;
using MacroDeck.Sdk.Ui;
using MacroDeck.Sdk.Widgets;
using MacroDeck.Ui.Components;
using MacroDeck.Ui.Model.Surfaces;
using MacroDeck.Ui.Runtime;

namespace DesktopOverlay;

public sealed class PluginIntegration : IPluginIntegration, IWidgetTypeProvider, IUiProvider
{
	private readonly OverlayController _controller;
	private string? _widgetType;
	public PluginIntegration(OverlayController controller)
	{
		_controller = controller;
		Actions = [new OverlayAction(controller, "toggle"), new OverlayAction(controller, "show"), new OverlayAction(controller, "hide")];
	}
	public string ProviderName => "Desktop Overlay";
	public IReadOnlyList<IActionDefinition> Actions { get; }
	public IReadOnlyList<UiSurfaceDeclaration> Surfaces { get; } =
	[
		new() { Kind = UiSurfaceKinds.Widget, SessionMode = UiSessionModes.Shared },
		new() { Kind = UiSurfaceKinds.Preview, SessionMode = UiSessionModes.Shared }
	];
	public Task InitializeAsync(IIntegrationContext context) => Task.CompletedTask;
	public Task ShutdownAsync() => _controller.StopAsync(CancellationToken.None);
	public IReadOnlyList<WidgetTypeDescriptor> GetWidgetTypes() =>
	[
		new("desktop-overlay", Strings.Widget.Name(), Strings.Widget.Description())
		{
			DefaultShortPressAction = new WidgetDefaultAction("toggle", new Dictionary<string, string>())
		}
	];
	public async Task InitializeAsync(IWidgetTypeProviderContext context, CancellationToken cancellationToken = default)
	{
		var registration = await context.RegisterWidgetTypeAsync(GetWidgetTypes()[0], cancellationToken);
		_widgetType = registration.WidgetTypeId;
	}
	public Task<IUiSession?> CreateSessionAsync(UiSessionRequest request, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();
		var surface = request.Surface;
		if (surface.Kind is not (UiSurfaceKinds.Widget or UiSurfaceKinds.Preview)
			|| !surface.Attributes.TryGetValue(UiWidgetSurfaceAttributes.WidgetType, out var type)
			|| type.GetString() != _widgetType)
			return Task.FromResult<IUiSession?>(null);
		var root = new UiButton
		{
			Key = "overlay", Background = "#183244", Direction = "column", Justify = "center", Align = "center", Gap = .05,
			Children =
			[
				new UiTextRun { Key = "title", Text = Strings.Widget.Name(), Size = .1, Wrap = true, MaxLines = 2 },
				new UiTextRun { Key = "hint", Text = Strings.Widget.Hint(), Size = .065, Wrap = true, MaxLines = 2 }
			]
		};
		return Task.FromResult<IUiSession?>(new ViewSession(new UiView(surface, root)));
	}
}
