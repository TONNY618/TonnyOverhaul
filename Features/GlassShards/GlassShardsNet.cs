using System;
using CUCoreLib.Helpers;
using CUCoreLib.Networking;
using Newtonsoft.Json.Linq;
using TonnyOverhaul.Core;
using TonnyOverhaul.Core.Net;
using UnityEngine;

namespace TonnyOverhaul.Features.GlassShards;

public class GlassShardsNet : FeatureModule {
	private const string ChGlassShards = "tonnyoverhaul.shards.req";

	public override void RegisterNet() {
		MultiplayerApi.RegisterServerHandler(ChGlassShards, payload => {
			if (payload is JObject obj) ApplyGlassShardsOnHost(obj);
			return null;
		});
	}

	public static void ApplyGlassShards(Limb limb, int shrapnelDelta, float irritationSeconds) {
		if (limb == null || limb.body == null) return;

		var limbIndex = Array.IndexOf(limb.body.limbs, limb);
		if (limbIndex < 0) return;

		var payload = new JObject {
			["cid"] = NetPlayers.GetClientIdFromBody(limb.body),
			["limb"] = limbIndex,
			["shrapnel"] = shrapnelDelta,
			["irr"] = irritationSeconds,
		};

		if (NetPlayers.IsAuthority)
			ApplyGlassShardsOnHost(payload);
		else
			MultiplayerApi.SendToServer(ChGlassShards, payload);
	}

	public static void ApplyGlassShardsOnHost(JObject obj) {
		var cid = obj.Value<uint?>("cid") ?? 0u;
		var limbIdx = obj.Value<int?>("limb") ?? -1;

		if (!NetPlayers.TryGetBodyByClientId(cid, out var body) || body == null || body.limbs is null ||
		    limbIdx < 0 || limbIdx >= body.limbs.Length) return;

		var limb = body.limbs[limbIdx];
		if (limb == null || limb.dismembered) return;

		var shrapnel = obj.Value<int?>("shrapnel") ?? 0;
		var irr = obj.Value<float?>("irr") ?? 0f;

		if (shrapnel != 0)
			limb.shrapnel += shrapnel;

		if (irr > 0f) {
			var status = limb.GetStatus<GlassShardsLimbStatus>();
			status.IrritationTimer = Mathf.Max(status.IrritationTimer, irr);
		}
	}
}
