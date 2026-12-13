using System.Collections.Generic;
using CUCoreLib.Helpers;
using CUCoreLib.Networking;
using Newtonsoft.Json.Linq;
using TonnyOverhaul.Core;
using TonnyOverhaul.Core.Net;
using UnityEngine;

namespace TonnyOverhaul.Features.Traps;

public class LightMineTrapNet : FeatureModule {
	private const string ChMineArm = "tonnyoverhaul.mine.arm";
	private const string ChMineDetonate = "tonnyoverhaul.mine.detonate";
	private const string ChMineHitFeedback = "tonnyoverhaul.mine.hit";

	internal static readonly List<LightMineTrap> ActiveMines = [];

	public override void RegisterNet() {
		MultiplayerApi.RegisterHandler(ChMineArm, payload => {
			if (payload is not JObject obj) return;

			var pos = new Vector2(obj.Value<float?>("x") ?? 0f, obj.Value<float?>("y") ?? 0f);

			var mine = NetSpatial.FindNearest(pos, ActiveMines);
			if (mine != null) mine.BeginArmClientVisuals();
		});

		MultiplayerApi.RegisterHandler(ChMineDetonate, payload => {
			if (payload is not JObject obj) return;

			var pos = new Vector2(obj.Value<float?>("x") ?? 0f, obj.Value<float?>("y") ?? 0f);

			var mine = NetSpatial.FindNearest(pos, ActiveMines);
			if (mine != null) mine.ExecuteDetonateVisualsAndDestroy();
		});

		MultiplayerApi.RegisterHandler(ChMineHitFeedback, payload => {
			if (payload is not JObject obj) return;

			var targetCid = obj.Value<uint?>("cid") ?? 0u;
			if (targetCid != NetPlayers.GetLocalClientId()) return;

			if (!CUCoreUtils.TryGetBody(out var localBody)) return;

			var fx = obj.Value<float?>("fx") ?? 0f;
			var fy = obj.Value<float?>("fy") ?? 0f;

			localBody.eyePanicTime = 1.5f;
			localBody.Ragdoll();
			localBody.shock = Mathf.Max(localBody.shock, 30f);
			localBody.rb.AddForce(new Vector2(fx, fy), ForceMode2D.Impulse);
		});
	}

	public static void BroadcastMineArm(Vector2 pos) {
		if (!NetPlayers.IsAuthority) return;

		MultiplayerApi.BroadcastEverywhere(ChMineArm, new JObject {["x"] = pos.x, ["y"] = pos.y});
	}

	public static void BroadcastMineDetonate(Vector2 pos) {
		if (!NetPlayers.IsAuthority) return;

		MultiplayerApi.BroadcastEverywhere(ChMineDetonate, new JObject {["x"] = pos.x, ["y"] = pos.y});
	}

	public static void BroadcastMineHitFeedback(uint targetCid, Vector2 impulse) {
		if (!NetPlayers.IsAuthority) return;

		MultiplayerApi.BroadcastEverywhere(ChMineHitFeedback, new JObject {
			["cid"] = targetCid,
			["fx"] = impulse.x,
			["fy"] = impulse.y,
		});
	}
}
