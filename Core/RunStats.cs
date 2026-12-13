using CUCoreLib.Networking;
using Newtonsoft.Json.Linq;
using TonnyOverhaul.Core.Net;

namespace TonnyOverhaul.Core;

public class RunStats : FeatureModule {
	private const string SyncModuleKey = "tonnyoverhaul.runStats";
	private const string ChStatsUpdate = "tonnyoverhaul.stats";

	public static int LampsEaten;
	public static int MinesTriggered;

	public static void Reset() {
		LampsEaten = 0;
		MinesTriggered = 0;
	}

	public override void RegisterNet() {
		MultiplayerApi.RegisterSyncModule(SyncModuleKey, CaptureJoinSnapshot, ApplyJoinSnapshot);

		MultiplayerApi.RegisterHandler(ChStatsUpdate, payload => {
			if (payload is not JObject obj) return;

			LampsEaten = obj.Value<int?>("lamps") ?? LampsEaten;
			MinesTriggered = obj.Value<int?>("mines") ?? MinesTriggered;
		});
	}

	public static void BroadcastStats() {
		if (!NetPlayers.IsAuthority) return;

		MultiplayerApi.BroadcastEverywhere(ChStatsUpdate, new JObject {
			["lamps"] = LampsEaten,
			["mines"] = MinesTriggered,
		});
	}

	private static JObject CaptureJoinSnapshot() {
		return new JObject {
			["lamps"] = LampsEaten,
			["mines"] = MinesTriggered,
		};
	}

	private static void ApplyJoinSnapshot(JObject? snapshot) {
		if (snapshot is null) return;

		LampsEaten = snapshot.Value<int?>("lamps") ?? 0;
		MinesTriggered = snapshot.Value<int?>("mines") ?? 0;
	}
}
