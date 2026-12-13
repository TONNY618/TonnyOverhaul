using System.Collections.Generic;
using CUCoreLib.Networking;
using Newtonsoft.Json.Linq;
using TonnyOverhaul.Core;
using TonnyOverhaul.Core.Net;
using UnityEngine;

namespace TonnyOverhaul.Features.Bioluminescence;

public class CaveLampStationNet : FeatureModule {
	private const string SyncModuleKey = "tonnyoverhaul.shrine";
	private const string ChShrineRequest = "tonnyoverhaul.shrine.req";
	private const string ChShrineDeplete = "tonnyoverhaul.shrine.deplete";

	internal static readonly List<CaveLampStation> ActiveStations = [];
	internal static readonly List<Vector2> DepletedShrines = [];

	public static void ResetWorldState() {DepletedShrines.Clear();}

	public override void RegisterNet() {
		MultiplayerApi.RegisterSyncModule(SyncModuleKey, CaptureJoinSnapshot, ApplyJoinSnapshot);

		MultiplayerApi.RegisterServerHandler(ChShrineRequest, payload => {
			if (payload is not JObject obj) return null;

			var pos = new Vector2(obj.Value<float?>("x") ?? 0f, obj.Value<float?>("y") ?? 0f);
			var clientId = obj.Value<uint?>("cid") ?? 0u;

			UseShrineOnHost(pos, clientId);
			return null;
		});

		MultiplayerApi.RegisterHandler(ChShrineDeplete, payload => {
			if (payload is not JObject obj) return;

			var pos = new Vector2(obj.Value<float?>("x") ?? 0f, obj.Value<float?>("y") ?? 0f);
			if (!NetPlayers.IsAuthority) DepletedShrines.Add(pos);

			var station = NetSpatial.FindNearest(pos, ActiveStations);
			if (station != null) station.ApplyDepletedVisual();
		});
	}

	public static void RequestUseShrine(Vector2 pos) {
		var localId = NetPlayers.GetLocalClientId();

		if (NetPlayers.IsAuthority) {
			UseShrineOnHost(pos, localId);
			return;
		}

		MultiplayerApi.SendToServer(ChShrineRequest, new JObject {
			["cid"] = localId,
			["x"] = pos.x,
			["y"] = pos.y,
		});
	}

	private static void UseShrineOnHost(Vector2 pos, uint clientId) {
		var station = NetSpatial.FindNearest(pos, ActiveStations);
		if (station == null || station.IsDepleted) return;

		station.MarkDepletedHost();
		Vector2 stationPos = station.transform.position;
		DepletedShrines.Add(stationPos);

		if (NetPlayers.TryGetBodyByClientId(clientId, out var body) && body != null) {
			LampGlowNet.GrantLampGlow(
				body,
				seconds: 25f,
				stacks: 1,
				countEaten: false,
				soundPos: stationPos
			);
		} else {
			NetSfx.PlayCustomLampSound(stationPos);
		}

		MultiplayerApi.BroadcastEverywhere(ChShrineDeplete, new JObject {
			["x"] = stationPos.x,
			["y"] = stationPos.y,
		});
	}

	private static JObject CaptureJoinSnapshot() {
		var shrines = new JArray();
		foreach (var pos in DepletedShrines) shrines.Add(new JObject {["x"] = pos.x, ["y"] = pos.y});

		return new JObject {
			["shrines"] = shrines,
		};
	}

	private static void ApplyJoinSnapshot(JObject? snapshot) {
		if (snapshot is null) return;

		DepletedShrines.Clear();

		if (snapshot["shrines"] is JArray shrines)
			foreach (var item in shrines) {
				if (item is not JObject obj) continue;

				var pos = new Vector2(obj.Value<float?>("x") ?? 0f, obj.Value<float?>("y") ?? 0f);
				DepletedShrines.Add(pos);

				var station = NetSpatial.FindNearest(pos, ActiveStations);
				if (station != null) station.ApplyDepletedVisual();
			}
	}
}
