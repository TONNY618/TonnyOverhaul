using System;
using CUCoreLib.Networking;
using Newtonsoft.Json.Linq;
using TonnyOverhaul.Core;
using TonnyOverhaul.Core.Net;
using UnityEngine;

namespace TonnyOverhaul.Features.Cybernetics;

public sealed class HydroNet : FeatureModule {
	private const string ChRepairReq = "tonnyoverhaul.hydro.repair.req";

	public override void RegisterNet() => MultiplayerApi.RegisterServerHandler(ChRepairReq, payload => {
		if (payload is JObject obj) ApplyRepairOnHost(obj);
		return null;
	});

	public static void SendSkinRepair(Limb? limb, float delta) {
		if (NetPlayers.IsAuthority || limb == null || limb.body == null || limb.body.limbs is null || limb.dismembered ||
		    float.IsNaN(delta) || float.IsInfinity(delta) || delta <= 0f) return;

		var limbIndex = Array.IndexOf(limb.body.limbs, limb);
		if (limbIndex < 0 || !NetPlayers.TryGetClientIdFromBody(limb.body, out var cid)) return;

		MultiplayerApi.SendToServer(ChRepairReq, new JObject {
			["cid"] = cid,
			["limb"] = limbIndex,
			["delta"] = Mathf.Clamp(delta, 0f, 100f),
		});
	}

	private static void ApplyRepairOnHost(JObject obj) {
		var cid = obj.Value<uint?>("cid") ?? 0u;
		var limbIdx = obj.Value<int?>("limb") ?? -1;
		var delta = obj.Value<float?>("delta") ?? 0f;

		if (float.IsNaN(delta) || float.IsInfinity(delta) || delta <= 0f ||
		    !NetPlayers.TryGetBodyByClientId(cid, out var body) || body == null || body.limbs is null ||
		    limbIdx < 0 || limbIdx >= body.limbs.Length) return;

		var limb = body.limbs[limbIdx];
		if (limb == null || limb.dismembered || !limb.IsCyber()) return;

		limb.skinHealth = Mathf.Clamp(limb.skinHealth + Mathf.Clamp(delta, 0f, 100f), 0f, 100f);
	}
}
