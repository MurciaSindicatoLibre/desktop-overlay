using MacroDeck.Sdk.Ui;
using MacroDeck.Ui.Model.Events;
using MacroDeck.Ui.Model.Nodes;
using MacroDeck.Ui.Model.Patches;
using MacroDeck.Ui.Runtime;

namespace DesktopOverlay;

internal sealed class ViewSession : IUiSession
{
	private readonly UiView _view;
	public ViewSession(UiView view)
	{
		_view = view;
		_view.Changed += OnChanged;
		_view.HandlerFaulted += OnFaulted;
	}
	public event EventHandler? Changed;
	public event EventHandler<UiSessionFaultedEventArgs>? Faulted;
	private void OnChanged(object? sender, EventArgs args) => Changed?.Invoke(this, args);
	private void OnFaulted(object? sender, UiHandlerFaultEventArgs args) => Faulted?.Invoke(this, new UiSessionFaultedEventArgs(args.Exception.Message, args.Exception));
	public UiTree BuildTree() => _view.Tree;
	public IReadOnlyList<UiPatch> DrainPatches() => _view.DrainPatches();
	public void Dispatch(UiEvent uiEvent) => _view.Dispatch(uiEvent);
	public ValueTask DisposeAsync()
	{
		_view.Changed -= OnChanged;
		_view.HandlerFaulted -= OnFaulted;
		_view.Dispose();
		return ValueTask.CompletedTask;
	}
}
