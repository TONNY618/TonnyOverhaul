using CUCoreLib.Helpers;
using CUCoreLib.Networking;
using Newtonsoft.Json.Linq;
using TonnyOverhaul.Core;
using TonnyOverhaul.Core.Net;
using UnityEngine;

namespace TonnyOverhaul.Features.Vitals;

public sealed class VitalsNet : FeatureModule {
	private const string ChBloodDeltaReq = "tonnyoverhaul.vitals.blood.req";

	public override void RegisterNet() {
		MultiplayerApi.RegisterServerHandler(ChBloodDeltaReq, payload => {
			if (payload is JObject obj) ApplyBloodDeltaOnHost(obj);
			return null!;
		});

		CUCoreUtils.OnHealPlayer += Vitals.ResetVitals;
	}

	public static void ApplyBloodDelta(Body? body, float delta) {
		if (body == null || float.IsNaN(delta) || float.IsInfinity(delta) || delta == 0f) return;

		delta = Mathf.Clamp(delta, -ToStatus.MaxFluidVolume, ToStatus.MaxFluidVolume);
		body.bloodVolume = Mathf.Clamp(body.bloodVolume + delta, 0f, ToStatus.MaxFluidVolume);

		if (NetPlayers.IsAuthority ||
		    !NetPlayers.TryGetClientIdFromBody(body, out var cid)) return;

		MultiplayerApi.SendToServer(ChBloodDeltaReq, new JObject {
			["cid"] = cid,
			["delta"] = delta,
		});
	}

	private static void ApplyBloodDeltaOnHost(JObject obj) {
		var cid = obj.Value<uint?>("cid") ?? 0u;
		var delta = obj.Value<float?>("delta") ?? 0f;

		if (float.IsNaN(delta) || float.IsInfinity(delta) || delta == 0f ||
		    !NetPlayers.TryGetBodyByClientId(cid, out var body) || body == null || !body.IsTonny()) return;

		delta = Mathf.Clamp(delta, -ToStatus.MaxFluidVolume, ToStatus.MaxFluidVolume);
		body.bloodVolume = Mathf.Clamp(body.bloodVolume + delta, 0f, ToStatus.MaxFluidVolume);
	}
}
