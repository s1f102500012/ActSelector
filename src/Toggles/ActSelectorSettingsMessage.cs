using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Multiplayer.Transport;

namespace ActSelector.Toggles;

public sealed class ActSelectorSettingsMessage : INetMessage, IPacketSerializable
{
	private const int MaxKeys = byte.MaxValue;

	public bool IsRequest { get; set; }

	public List<string> EnabledActs { get; set; } = [];

	public bool ShouldBroadcast => false;

	public bool ShouldBuffer => true;

	public NetTransferMode Mode => NetTransferMode.Reliable;

	public LogLevel LogLevel => LogLevel.Debug;

	public static ActSelectorSettingsMessage WithEnabledActs(IEnumerable<string> keys) => new() { EnabledActs = keys.ToList() };

	public static ActSelectorSettingsMessage Request() => new() { IsRequest = true };

	public void Serialize(PacketWriter writer)
	{
		if (EnabledActs.Count > MaxKeys)
		{
			ModLog.Warn($"Only the first {MaxKeys} of {EnabledActs.Count} enabled acts fit in one message.");
		}

		int count = Math.Min(EnabledActs.Count, MaxKeys);
		writer.WriteBool(IsRequest);
		writer.WriteByte((byte)count, 8);
		foreach (string key in EnabledActs.Take(count))
		{
			writer.WriteString(key);
		}
	}

	public void Deserialize(PacketReader reader)
	{
		IsRequest = reader.ReadBool();
		int count = reader.ReadByte(8);
		EnabledActs = new List<string>(count);
		for (int i = 0; i < count; i++)
		{
			EnabledActs.Add(reader.ReadString());
		}
	}
}
