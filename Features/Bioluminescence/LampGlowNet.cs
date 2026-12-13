using CUCoreLib.Helpers;
using CUCoreLib.Networking;
using Newtonsoft.Json.Linq;
using TonnyOverhaul.Core;
using TonnyOverhaul.Core.Net;
using UnityEngine;

namespace TonnyOverhaul.Features.Bioluminescence;

public class LampGlowNet : FeatureModule {
	private const string SyncModuleKey = "tonnyoverhaul.glow";
	private const string ChRequestGlow = "tonnyoverhaul.glow.req";
	private const string ChGlowVisual = "tonnyoverhaul.glow.vis";

	public override void RegisterNet() {
		MultiplayerApi.RegisterSyncModule(SyncModuleKey, CaptureJoinSnapshot, ApplyJoinSnapshot);

		MultiplayerApi.RegisterServerHandler(ChRequestGlow, payload => {
			if (payload is JObject obj) ApplyGlowOnHost(obj);
			return null;
		});

		MultiplayerApi.RegisterHandler(ChGlowVisual, payload => {
			if (payload is not JObject obj) return;
			var clientId = obj.Value<uint?>("cid") ?? 0u;
			var remaining = obj.Value<float?>("rem") ?? 0f;
			var stacks = obj.Value<int?>("stk") ?? 0;

			if (!NetPlayers.TryGetBodyByClientId(clientId, out var body) || body == null) return;

			var glow = body.GetStatus<LampGlowStatus>();
			glow.RemainingSeconds = remaining;
			glow.Stacks = stacks;
		});
	}

	public static void BroadcastGlowVisual(uint clientId, LampGlowStatus glow) {
		if (!NetPlayers.IsAuthority) return;

		MultiplayerApi.BroadcastEverywhere(ChGlowVisual, new JObject {
			["cid"] = clientId,
			["rem"] = glow.RemainingSeconds,
			["stk"] = glow.Stacks,
		});
	}

	public static void GrantLampGlow(Body target, float seconds, int stacks, bool countEaten, Vector2? soundPos = null) {
		var cid = NetPlayers.GetClientIdFromBody(target);
		var payload = new JObject {
			["cid"] = cid,
			["sec"] = seconds,
			["stk"] = stacks,
			["eaten"] = countEaten,
			["hasSound"] = soundPos.HasValue,
			["sx"] = soundPos?.x ?? 0f,
			["sy"] = soundPos?.y ?? 0f,
		};

		if (NetPlayers.IsAuthority)
			ApplyGlowOnHost(payload);
		else
			MultiplayerApi.SendToServer(ChRequestGlow, payload);
	}

	private static void ApplyGlowOnHost(JObject obj) {
		var cid = obj.Value<uint?>("cid") ?? 0u;
		if (!NetPlayers.TryGetBodyByClientId(cid, out var body) || body == null) return;

		var sec = obj.Value<float?>("sec") ?? 0f;
		var stk = obj.Value<int?>("stk") ?? 0;
		var eaten = obj.Value<bool?>("eaten") ?? false;

		var glow = body.GetStatus<LampGlowStatus>();
		glow.RemainingSeconds += sec;
		glow.Stacks += stk;

		var maxStacks = PluginConfig.MaxGlowStacks;
		if (maxStacks > 0 && glow.Stacks > maxStacks)
			glow.Stacks = maxStacks;

		BroadcastGlowVisual(cid, glow);

		if (eaten) {
			RunStats.LampsEaten += 1;
			RunStats.BroadcastStats();
		}

		if (obj.Value<bool?>("hasSound") ?? false)
			NetSfx.PlayCustomLampSound(new Vector2(obj.Value<float?>("sx") ?? 0f, obj.Value<float?>("sy") ?? 0f));
	}

	private static JObject CaptureJoinSnapshot() {
		var glows = new JArray();
		foreach (var (cid, body) in NetPlayers.EnumeratePlayers()) {
			var glow = body.GetStatus<LampGlowStatus>();
			if (glow.RemainingSeconds <= 0f) continue;
			glows.Add(new JObject {
				["cid"] = cid,
				["rem"] = glow.RemainingSeconds,
				["stk"] = glow.Stacks,
			});
		}

		return new JObject {
			["glows"] = glows,
		};
	}

	private static void ApplyJoinSnapshot(JObject? snapshot) {
		if (snapshot?["glows"] is JArray glows)
			foreach (var item in glows) {
				if (item is not JObject obj) continue;

				var cid = obj.Value<uint?>("cid") ?? 0u;
				if (!NetPlayers.TryGetBodyByClientId(cid, out var body) || body == null) continue;

				var glow = body.GetStatus<LampGlowStatus>();
				glow.RemainingSeconds = obj.Value<float?>("rem") ?? 0f;
				glow.Stacks = obj.Value<int?>("stk") ?? 0;
			}
	}
}
