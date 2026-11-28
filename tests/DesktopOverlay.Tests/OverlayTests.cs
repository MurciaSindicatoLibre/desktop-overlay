using System.Text.Json;
using System.Diagnostics;
using DesktopOverlay;
using MacroDeck.Sdk.Ui;
using MacroDeck.Sdk.Widgets;
using MacroDeck.Ui.Model.Surfaces;
using NUnit.Framework;

namespace DesktopOverlay.Tests;

[TestFixture]
public sealed class OverlayTests
{
	private sealed class WidgetContext : IWidgetTypeProviderContext
	{
		public WidgetTypeDescriptor? Descriptor { get; private set; }
		public Task<WidgetTypeRegistration> RegisterWidgetTypeAsync(WidgetTypeDescriptor descriptor, CancellationToken cancellationToken)
		{
			cancellationToken.ThrowIfCancellationRequested();
			Descriptor = descriptor;
			return Task.FromResult(new WidgetTypeRegistration("test.provider::" + descriptor.Id, "test.provider"));
		}
		public Task UnregisterWidgetTypeAsync(string widgetTypeId, CancellationToken cancellationToken) => Task.CompletedTask;
	}

	[Test]
	public async Task Registration_keeps_one_stable_widget_and_a_real_default_action()
	{
		await using var controller = new OverlayController();
		var integration = new PluginIntegration(controller);
		var context = new WidgetContext();
		await integration.InitializeAsync(context);
		await integration.InitializeAsync(context);
		Assert.That(context.Descriptor!.Id, Is.EqualTo("desktop-overlay"));
		Assert.That(integration.Actions.Select(action => action.Id), Does.Contain(context.Descriptor.DefaultShortPressAction!.ActionId));
		Assert.That(integration.GetWidgetTypes(), Has.Count.EqualTo(1));
	}

	[Test]
	public async Task Picker_preview_draws_without_starting_any_process_or_requiring_a_data_directory()
	{
		await using var controller = new OverlayController();
		var integration = new PluginIntegration(controller);
		await integration.InitializeAsync(new WidgetContext());
		var request = new UiSessionRequest
		{
			UiModelVersion = 1,
			Surface = new UiSurface
			{
				Kind = UiSurfaceKinds.Preview, SessionMode = UiSessionModes.Shared,
				Attributes = new Dictionary<string, JsonElement>
				{
					[UiWidgetSurfaceAttributes.WidgetType] = JsonSerializer.SerializeToElement("test.provider::desktop-overlay"),
					["sample"] = JsonSerializer.SerializeToElement(true)
				}
			}
		};
		await using var session = await integration.CreateSessionAsync(request, CancellationToken.None);
		Assert.That(session, Is.Not.Null);
		Assert.That(session!.BuildTree().Root.Type, Is.EqualTo("ui.button"));
		Assert.That(session.BuildTree().Root.Children, Has.Count.EqualTo(2));
	}

	[Test]
	public async Task Another_providers_widget_is_declined()
	{
		await using var controller = new OverlayController();
		var integration = new PluginIntegration(controller);
		await integration.InitializeAsync(new WidgetContext());
		var request = new UiSessionRequest { UiModelVersion = 1, Surface = new UiSurface
		{
			Kind = UiSurfaceKinds.Widget,
			SessionMode = UiSessionModes.Shared,
			Attributes = new Dictionary<string, JsonElement> { [UiWidgetSurfaceAttributes.WidgetType] = JsonSerializer.SerializeToElement("other.provider::desktop-overlay") }
		} };
		Assert.That(await integration.CreateSessionAsync(request, CancellationToken.None), Is.Null);
	}

	[Test]
	public async Task Close_is_idempotent_and_cancellation_is_respected()
	{
		await using var controller = new OverlayController();
		await controller.ExecuteAsync("hide", CancellationToken.None);
		await controller.ExecuteAsync("hide", CancellationToken.None);
		using var canceled = new CancellationTokenSource();
		canceled.Cancel();
		Assert.That(async () => await controller.ExecuteAsync("show", canceled.Token), Throws.InstanceOf<OperationCanceledException>());
	}

	[Test]
	public void Spanish_and_English_labels_are_available()
	{
		Assert.That(Strings.LocalizationCatalog.Cultures, Does.Contain("en").And.Contain("es"));
		Assert.That(Strings.LocalizationCatalog.KeysOf("en"), Does.Contain("Widget.Name"));
	}

	[Test, NonParallelizable]
	public async Task Native_window_starts_once_and_closes_when_the_controller_stops()
	{
		var previousData = Environment.GetEnvironmentVariable("MACRO_DECK_PLUGIN_DATA_DIRECTORY");
		var data = Path.Combine(TestContext.CurrentContext.WorkDirectory, "native-test-data");
		var existing = Process.GetProcessesByName("DesktopOverlay.Window").Select(p => { using (p) return p.Id; }).ToHashSet();
		Environment.SetEnvironmentVariable("MACRO_DECK_PLUGIN_DATA_DIRECTORY", data);
		try
		{
			await using var controller = new OverlayController();
			await controller.ExecuteAsync("show", CancellationToken.None);
			await controller.ExecuteAsync("show", CancellationToken.None);
			var launched = Process.GetProcessesByName("DesktopOverlay.Window").Where(p => !existing.Contains(p.Id)).ToArray();
			try
			{
				Assert.That(launched, Has.Length.EqualTo(1));
				Assert.That(launched[0].HasExited, Is.False);
				await controller.StopAsync(CancellationToken.None);
				Assert.That(launched[0].HasExited, Is.True);
			}
			finally { foreach (var process in launched) process.Dispose(); }
		}
		finally { Environment.SetEnvironmentVariable("MACRO_DECK_PLUGIN_DATA_DIRECTORY", previousData); }
	}
}
