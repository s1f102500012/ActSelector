using Godot;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace ActSelector.Ui.Kit;

internal sealed class HotkeyScope
{
	private readonly Node _owner;
	private readonly (string Hotkey, Action Action)[] _bindings;
	private bool _active;

	public HotkeyScope(Node owner, params (string Hotkey, Action Action)[] bindings)
	{
		_owner = owner;
		_bindings = bindings;
		owner.TreeExiting += Deactivate;
	}

	public void Activate()
	{
		if (_active || NHotkeyManager.Instance is not { } hotkeys)
		{
			return;
		}

		_active = true;
		hotkeys.AddBlockingScreen(_owner);
		foreach ((string hotkey, Action action) in _bindings)
		{
			hotkeys.PushHotkeyReleasedBinding(hotkey, _owner, action);
		}
	}

	public void Deactivate()
	{
		if (!_active)
		{
			return;
		}

		_active = false;
		if (NHotkeyManager.Instance is not { } hotkeys)
		{
			return;
		}

		hotkeys.RemoveBlockingScreen(_owner);
		foreach ((string hotkey, Action action) in _bindings)
		{
			hotkeys.RemoveHotkeyReleasedBinding(hotkey, _owner, action);
		}
	}
}
