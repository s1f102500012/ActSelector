using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Lobby;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using ActSelector.Toggles;
using ActSelector.Ui;

namespace ActSelector;

[HarmonyPatch(typeof(NCharacterSelectScreen))]
internal static class CharacterSelectPatches
{
	[HarmonyPostfix]
	[HarmonyPatch(nameof(NCharacterSelectScreen.InitializeSingleplayer))]
	private static void AfterSingleplayer(NCharacterSelectScreen __instance)
	{
		PatchGuard.Run(() => HostSync.Attach(__instance.Lobby.NetService));
		AttachMenu(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPatch(nameof(NCharacterSelectScreen.InitializeMultiplayerAsHost), typeof(INetGameService), typeof(int))]
	private static void AfterHosting(NCharacterSelectScreen __instance, INetGameService gameService)
	{
		PatchGuard.Run(() => HostSync.Attach(gameService));
		AttachMenu(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPatch(nameof(NCharacterSelectScreen.InitializeMultiplayerAsClient), typeof(INetGameService), typeof(ClientLobbyJoinResponseMessage))]
	private static void AfterJoining(NCharacterSelectScreen __instance, INetGameService gameService)
	{
		PatchGuard.Run(() =>
		{
			HostSync.Attach(gameService);
			HostSync.RequestFromHost();
		});
		AttachMenu(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPatch(nameof(NCharacterSelectScreen.PlayerConnected))]
	private static void AfterPlayerJoined() => PatchGuard.Run(CharacterSelectOverlay.Refresh);

	[HarmonyPostfix]
	[HarmonyPatch(nameof(NCharacterSelectScreen.RemotePlayerDisconnected))]
	private static void AfterPlayerLeft() => PatchGuard.Run(CharacterSelectOverlay.Refresh);

	[HarmonyPrefix]
	[HarmonyPatch(nameof(NCharacterSelectScreen.OnSubmenuClosed))]
	private static void BeforeLeaving() => PatchGuard.Run(CharacterSelectOverlay.Remove);

	[HarmonyPostfix]
	[HarmonyPatch(typeof(StartRunLobby), nameof(StartRunLobby.CleanUp))]
	private static void AfterLobbyCleanUp(StartRunLobby __instance) => PatchGuard.Run(() => HostSync.Detach(__instance.NetService));

	private static void AttachMenu(NCharacterSelectScreen screen) => PatchGuard.Run(() => CharacterSelectOverlay.Attach(screen));
}
