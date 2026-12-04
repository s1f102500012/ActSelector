using Godot;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Unlocks;

namespace ActSelector.Ui;

internal static class CharacterSelectOverlay
{
	private static ActMenu? _menu;

	private static ActMenu? Live => _menu is { IsAlive: true } menu ? menu : null;

	public static void Attach(NCharacterSelectScreen screen)
	{
		Remove();
		foreach (Node stale in screen.GetChildren().Where(child => child.Name == ActMenu.RootName))
		{
			screen.RemoveChild(stale);
			stale.QueueFree();
		}

		_menu = new ActMenu(screen, ActInfo.CollectSlots(), () => LobbyUnlocks(screen));
		ModLog.Info("Character select overlay attached.");
	}

	public static void Remove()
	{
		_menu?.Remove();
		_menu = null;
	}

	public static void Refresh() => Live?.RefreshHints();

	public static void SyncReadyState(NCharacterSelectScreen screen) => Live?.SetLocked(screen.Lobby?.LocalPlayer.isReady ?? false);

	private static UnlockState LobbyUnlocks(NCharacterSelectScreen screen) =>
		screen.Lobby is { } lobby
			? new UnlockState(lobby.Players.Select(player => UnlockState.FromSerializable(player.unlockState)))
			: UnlockState.all;
}
