using MegaCrit.Sts2.Core.Multiplayer.Game;

namespace ActSelector.Toggles;

internal static class HostSync
{
	private static INetGameService? _service;

	public static void Attach(INetGameService service)
	{
		if (ReferenceEquals(_service, service))
		{
			return;
		}

		Release();
		service.RegisterMessageHandler<ActSelectorSettingsMessage>(OnMessage);
		_service = service;
		ActToggles.EnterSession(service.Type);
		ModLog.Info($"Sync attached: {service.Type}.");
	}

	public static void Detach(INetGameService service)
	{
		if (ReferenceEquals(_service, service))
		{
			Release();
		}
	}

	public static void Broadcast()
	{
		if (_service is { Type: NetGameType.Host } host)
		{
			SendSettings(host, peer: null);
		}
	}

	public static void RequestFromHost()
	{
		if (_service is { Type: NetGameType.Client } client)
		{
			Send(client, ActSelectorSettingsMessage.Request(), "settings request", peer: null);
		}
	}

	private static void Release()
	{
		if (_service is not { } service)
		{
			return;
		}

		_service = null;
		try
		{
			service.UnregisterMessageHandler<ActSelectorSettingsMessage>(OnMessage);
		}
		catch (Exception ex)
		{
			ModLog.Warn($"Failed to unregister the sync handler: {ex}");
		}

		ActToggles.LeaveSession();
		ModLog.Info("Sync detached.");
	}

	private static void OnMessage(ActSelectorSettingsMessage message, ulong senderId)
	{
		switch (_service)
		{
			case { Type: NetGameType.Client } when !message.IsRequest:
				ActToggles.ReceiveHost(message.EnabledActs);
				ModLog.Info($"Host enabled acts from {senderId}: [{string.Join(", ", message.EnabledActs)}].");
				break;
			case { Type: NetGameType.Host } host when message.IsRequest:
				SendSettings(host, peer: senderId);
				break;
		}
	}

	private static void SendSettings(INetGameService host, ulong? peer)
	{
		IReadOnlyList<string> enabled = ActToggles.LocalEnabledKeys;
		Send(host, ActSelectorSettingsMessage.WithEnabledActs(enabled), $"enabled acts [{string.Join(", ", enabled)}]", peer);
	}

	private static void Send(INetGameService service, ActSelectorSettingsMessage message, string description, ulong? peer)
	{
		try
		{
			if (peer is { } id)
			{
				service.SendMessage(message, id);
			}
			else
			{
				service.SendMessage(message);
			}

			ModLog.Debug($"Sent {description} to {peer?.ToString() ?? "everyone"}.");
		}
		catch (Exception ex)
		{
			ModLog.Warn($"Failed to send {description}: {ex}");
		}
	}
}
