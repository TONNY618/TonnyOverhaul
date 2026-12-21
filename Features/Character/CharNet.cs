using System.Collections.Generic;
using CUCoreLib.Helpers;
using CUCoreLib.Networking;
using Newtonsoft.Json.Linq;
using TonnyOverhaul.Core;
using TonnyOverhaul.Core.Net;

namespace TonnyOverhaul.Features.Character;

public sealed class CharNet : FeatureModule {
	private const string SyncModuleKey = "tonnyoverhaul.chars";
	private const string ChCharReq = "tonnyoverhaul.char.init.req";
	private const string ChCharSync = "tonnyoverhaul.char.init.sync";

	private static readonly HashSet<uint> ClientIds = [];

	public override void RegisterNet() {
		MultiplayerApi.RegisterSyncModule(SyncModuleKey, CaptureJoinSnapshot, ApplyJoinSnapshot);

		MultiplayerBridge.RegisterServerHandler(ChCharReq, (clientId, payload) => {
			if (payload is JObject obj) SetStateOnHost(clientId, obj.Value<bool?>("isTonny") ?? false);
			return null;
		});

		MultiplayerApi.RegisterHandler(ChCharSync, payload => {
			if (payload is not JObject obj) return;

			var cid = obj.Value<uint?>("cid") ?? 0u;
			var isTonny = obj.Value<bool?>("isTonny") ?? false;

			if (isTonny) {
				ClientIds.Add(cid);

				NetPlayers.ResetCache();

				if (NetPlayers.TryGetBodyByClientId(cid, out var body) && body != null) ApplyToBody(body, true);
			} else {
				ClientIds.Remove(cid);
			}
		});
	}

	public static void NotifyLocalSpawn(Body body, bool isTonny) {
		if (!MultiplayerApi.IsRunning) return;

		var localId = NetPlayers.GetLocalClientId();

		if (NetPlayers.IsAuthority) {
			SetStateOnHost(localId, isTonny, body);
			return;
		}

		if (isTonny)
			ClientIds.Add(localId);
		else
			ClientIds.Remove(localId);

		MultiplayerApi.SendToServer(ChCharReq, new JObject {
			["isTonny"] = isTonny,
		});
	}

	public static bool ShouldBeTonny(Body? body) {
		if (ClientIds.Count == 0 || body == null) return false;

		return NetPlayers.TryGetClientIdFromBody(body, out var cid) && ClientIds.Contains(cid);
	}

	private static JObject CaptureJoinSnapshot() {
		var ids = new JArray();
		foreach (var cid in ClientIds) ids.Add(cid);

		return new JObject {
			["tonnyIds"] = ids,
		};
	}

	private static void SetStateOnHost(uint cid, bool isTonny, Body? knownBody = null) {
		if (isTonny) {
			ClientIds.Add(cid);

			var body = knownBody;
			if (body == null) {
				NetPlayers.ResetCache();
				NetPlayers.TryGetBodyByClientId(cid, out body);
			}

			if (body != null) ApplyToBody(body, true);
		} else {
			ClientIds.Remove(cid);
		}

		MultiplayerApi.BroadcastEverywhere(ChCharSync, new JObject {
			["cid"] = cid,
			["isTonny"] = isTonny,
		});
	}

	private static void ApplyToBody(Body body, bool isTonny) {
		if (!isTonny) return;

		if (body.GetStatus<ToStatus>().IsTonny) {
			body.charType = ToIdentity.CharType;
			ToIdentity.SetQuirks(body);
			return;
		}

		ToIdentity.Initialize(body);
	}

	private static void ApplyJoinSnapshot(JObject? snapshot) {
		if (snapshot?["tonnyIds"] is not JArray ids) return;

		ClientIds.Clear();
		NetPlayers.ResetCache();

		foreach (var entry in ids) {
			var cid = entry.Value<uint>();
			ClientIds.Add(cid);

			if (NetPlayers.TryGetBodyByClientId(cid, out var body) && body != null) ApplyToBody(body, true);
		}
	}
}
