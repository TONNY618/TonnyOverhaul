using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using CUCoreLib.Helpers;
using CUCoreLib.Networking;
using Newtonsoft.Json.Linq;
using TonnyOverhaul.Features.Bioluminescence;
using TonnyOverhaul.Features.GlassShards;
using TonnyOverhaul.Features.Traps;
using UnityEngine;

namespace TonnyOverhaul.Core;

public static class ModNet {
	private const string SyncModuleKey = "to.state";
	private const string ChStatsUpdate = "to.stats";
	private const string ChRequestGlow = "to.glow.req";
	private const string ChGlowVisual = "to.glow.vis";
	private const string ChGlassShards = "to.shards.req";
	private const string ChSound = "to.sound";
	private const string ChShrineRequest = "to.shrine.req";
	private const string ChShrineDeplete = "to.shrine.deplete";
	private const string ChMineArm = "to.mine.arm";
	private const string ChMineDetonate = "to.mine.detonate";
	private const string ChMineHitFeedback = "to.mine.hit";

	internal static readonly List<CaveLampStation> ActiveStations = [];
	internal static readonly List<LightMineTrap> ActiveMines = [];
	internal static readonly List<Vector2> DepletedShrines = [];

	private static Type? _scavPlayerType;
	private static MemberInfo? _localPlayerMember;
	private static MemberInfo? _playersDictMember;
	private static MemberInfo? _playerIdMember;
	private static MemberInfo? _playerBodyMember;

	private static int _cachedPlayersFrame = -1;
	private static readonly List<(uint ClientId, Body Body)> CachedPlayers = [];

	public static bool IsAuthority => !MultiplayerApi.IsRunning || MultiplayerApi.IsServer;

	public static void ResetWorldState() {
		DepletedShrines.Clear();
		CachedPlayers.Clear();
		_cachedPlayersFrame = -1;
	}

	public static void Register() {
		MultiplayerApi.RegisterSyncModule(SyncModuleKey, CaptureJoinSnapshot, ApplyJoinSnapshot);

		MultiplayerApi.RegisterHandler(ChStatsUpdate, payload => {
			if (payload is not JObject obj) return;
			RunStats.LampsEaten = obj.Value<int?>("lamps") ?? RunStats.LampsEaten;
			RunStats.MinesTriggered = obj.Value<int?>("mines") ?? RunStats.MinesTriggered;
		});

		MultiplayerApi.RegisterServerHandler(ChRequestGlow, payload => {
			if (payload is JObject obj) ApplyGlowOnHost(obj);
			return null;
		});

		MultiplayerApi.RegisterHandler(ChGlowVisual, payload => {
			if (payload is not JObject obj) return;
			var clientId = obj.Value<uint?>("cid") ?? 0u;
			var remaining = obj.Value<float?>("rem") ?? 0f;
			var stacks = obj.Value<int?>("stk") ?? 0;

			if (!TryGetBodyByClientId(clientId, out var body) || body == null) return;

			var glow = body.GetStatus<LampGlowStatus>();
			glow.RemainingSeconds = remaining;
			glow.Stacks = stacks;
		});

		MultiplayerApi.RegisterServerHandler(ChGlassShards, payload => {
			if (payload is JObject obj) ApplyGlassShardsOnHost(obj);
			return null;
		});

		MultiplayerApi.RegisterHandler(ChSound, payload => {
			if (payload is not JObject obj) return;

			var soundId = obj.Value<string>("id");
			if (string.IsNullOrWhiteSpace(soundId)) return;

			var hasPos = obj.Value<bool?>("hasPos") ?? false;
			var pos = new Vector2(obj.Value<float?>("x") ?? 0f, obj.Value<float?>("y") ?? 0f);

			if (soundId == "custom_lamp") {
				if (AssetStore.CustomSound == null) return;
				if (hasPos)
					Sound.Play(AssetStore.CustomSound, pos);
				else
					AssetStore.AudioSource.PlayOneShot(AssetStore.CustomSound);
				return;
			}

			Sound.Play(soundId, pos, !hasPos);
		});

		MultiplayerApi.RegisterServerHandler(ChShrineRequest, payload => {
			if (payload is not JObject obj) return null;

			var pos = new Vector2(obj.Value<float?>("x") ?? 0f, obj.Value<float?>("y") ?? 0f);
			var clientId = obj.Value<uint?>("cid") ?? 0u;

			var station = FindNearest(pos, ActiveStations);
			if (station == null || station.IsDepleted) return null;

			station.MarkDepletedHost();
			DepletedShrines.Add(station.transform.position);

			if (TryGetBodyByClientId(clientId, out var body) && body != null) {
				var glow = body.GetStatus<LampGlowStatus>();
				glow.RemainingSeconds += 25f;
				glow.Stacks++;
				BroadcastGlowVisual(clientId, glow);
			}

			MultiplayerApi.BroadcastEverywhere(ChShrineDeplete, new JObject {
				["x"] = station.transform.position.x,
				["y"] = station.transform.position.y,
			});

			PlayCustomLampSound(station.transform.position);
			return null;
		});

		MultiplayerApi.RegisterHandler(ChShrineDeplete, payload => {
			if (payload is not JObject obj) return;

			var pos = new Vector2(obj.Value<float?>("x") ?? 0f, obj.Value<float?>("y") ?? 0f);
			if (!IsAuthority) DepletedShrines.Add(pos);

			var station = FindNearest(pos, ActiveStations);
			if (station != null) station.ApplyDepletedVisual();
		});

		MultiplayerApi.RegisterHandler(ChMineArm, payload => {
			if (payload is not JObject obj) return;

			var pos = new Vector2(obj.Value<float?>("x") ?? 0f, obj.Value<float?>("y") ?? 0f);

			var mine = FindNearest(pos, ActiveMines);
			if (mine != null) mine.BeginArmClientVisuals();
		});

		MultiplayerApi.RegisterHandler(ChMineDetonate, payload => {
			if (payload is not JObject obj) return;

			var pos = new Vector2(obj.Value<float?>("x") ?? 0f, obj.Value<float?>("y") ?? 0f);

			var mine = FindNearest(pos, ActiveMines);
			if (mine != null) mine.ExecuteDetonateVisualsAndDestroy();
		});

		MultiplayerApi.RegisterHandler(ChMineHitFeedback, payload => {
			if (payload is not JObject obj) return;

			var targetCid = obj.Value<uint?>("cid") ?? 0u;
			if (targetCid != GetLocalClientId()) return;

			if (!CUCoreUtils.TryGetBody(out var localBody)) return;

			var fx = obj.Value<float?>("fx") ?? 0f;
			var fy = obj.Value<float?>("fy") ?? 0f;

			localBody.eyePanicTime = 1.5f;
			localBody.Ragdoll();
			localBody.shock = Mathf.Max(localBody.shock, 30f);
			localBody.rb.AddForce(new Vector2(fx, fy), ForceMode2D.Impulse);
		});
	}

	public static void BroadcastStats() {
		if (!IsAuthority) return;
		MultiplayerApi.BroadcastEverywhere(ChStatsUpdate, new JObject {
			["lamps"] = RunStats.LampsEaten,
			["mines"] = RunStats.MinesTriggered,
		});
	}

	public static void PlayCustomLampSound(Vector2? worldPos) {
		var payload = new JObject {
			["id"] = "custom_lamp",
			["hasPos"] = worldPos.HasValue,
			["x"] = worldPos?.x ?? 0f,
			["y"] = worldPos?.y ?? 0f,
		};
		MultiplayerApi.BroadcastEverywhere(ChSound, payload);
	}

	public static void PlaySoundEverywhere(string clipName, Vector2 worldPos) => MultiplayerApi.BroadcastEverywhere(ChSound, new JObject {
		["id"] = clipName,
		["hasPos"] = true,
		["x"] = worldPos.x,
		["y"] = worldPos.y,
	});

	public static void GrantLampGlow(Body target, float seconds, int stacks, bool countEaten, Vector2? soundPos = null) {
		var cid = GetClientIdFromBody(target);
		var payload = new JObject {
			["cid"] = cid,
			["sec"] = seconds,
			["stk"] = stacks,
			["eaten"] = countEaten,
			["hasSound"] = soundPos.HasValue,
			["sx"] = soundPos?.x ?? 0f,
			["sy"] = soundPos?.y ?? 0f,
		};

		if (IsAuthority)
			ApplyGlowOnHost(payload);
		else
			MultiplayerApi.SendToServer(ChRequestGlow, payload);
	}

	public static void ApplyGlassShards(Limb limb, int shrapnelDelta, float irritationSeconds) {
		if (limb == null || limb.body == null) return;

		var limbIndex = Array.IndexOf(limb.body.limbs, limb);
		if (limbIndex < 0) return;

		var payload = new JObject {
			["cid"] = GetClientIdFromBody(limb.body),
			["limb"] = limbIndex,
			["shrapnel"] = shrapnelDelta,
			["irr"] = irritationSeconds,
		};

		if (IsAuthority)
			ApplyGlassShardsOnHost(payload);
		else
			MultiplayerApi.SendToServer(ChGlassShards, payload);
	}

	public static void RequestUseShrine(Vector2 pos) {
		var payload = new JObject {
			["cid"] = GetLocalClientId(),
			["x"] = pos.x,
			["y"] = pos.y,
		};

		if (IsAuthority) {
			var station = FindNearest(pos, ActiveStations);
			if (station == null || station.IsDepleted) return;

			station.MarkDepletedHost();
			DepletedShrines.Add(station.transform.position);

			if (CUCoreUtils.TryGetBody(out var local)) {
				var glow = local.GetStatus<LampGlowStatus>();
				glow.RemainingSeconds += 25f;
				glow.Stacks++;
				BroadcastGlowVisual(GetLocalClientId(), glow);
			}

			MultiplayerApi.BroadcastEverywhere(ChShrineDeplete, new JObject {
				["x"] = station.transform.position.x,
				["y"] = station.transform.position.y,
			});

			PlayCustomLampSound(station.transform.position);
		} else {
			MultiplayerApi.SendToServer(ChShrineRequest, payload);
		}
	}

	public static void BroadcastMineArm(Vector2 pos) {
		if (!IsAuthority) return;

		MultiplayerApi.BroadcastEverywhere(ChMineArm, new JObject {["x"] = pos.x, ["y"] = pos.y});
	}

	public static void BroadcastMineDetonate(Vector2 pos) {
		if (!IsAuthority) return;

		MultiplayerApi.BroadcastEverywhere(ChMineDetonate, new JObject {["x"] = pos.x, ["y"] = pos.y});
	}

	public static void BroadcastMineHitFeedback(uint targetCid, Vector2 impulse) {
		if (!IsAuthority) return;

		MultiplayerApi.BroadcastEverywhere(ChMineHitFeedback, new JObject {
			["cid"] = targetCid,
			["fx"] = impulse.x,
			["fy"] = impulse.y,
		});
	}

	public static void BroadcastGlowVisual(uint clientId, LampGlowStatus glow) {
		if (!IsAuthority) return;

		MultiplayerApi.BroadcastEverywhere(ChGlowVisual, new JObject {
			["cid"] = clientId,
			["rem"] = glow.RemainingSeconds,
			["stk"] = glow.Stacks,
		});
	}

	private static void ApplyGlowOnHost(JObject obj) {
		var cid = obj.Value<uint?>("cid") ?? 0u;
		if (!TryGetBodyByClientId(cid, out var body) || body == null) return;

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
			BroadcastStats();
		}

		if (obj.Value<bool?>("hasSound") ?? false)
			PlayCustomLampSound(new Vector2(obj.Value<float?>("sx") ?? 0f, obj.Value<float?>("sy") ?? 0f));
	}

	private static void ApplyGlassShardsOnHost(JObject obj) {
		var cid = obj.Value<uint?>("cid") ?? 0u;
		var limbIdx = obj.Value<int?>("limb") ?? -1;

		if (!TryGetBodyByClientId(cid, out var body) || body == null || body.limbs is null ||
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

	private static JObject CaptureJoinSnapshot() {
		var shrines = new JArray();
		foreach (var pos in DepletedShrines) shrines.Add(new JObject {["x"] = pos.x, ["y"] = pos.y});

		var glows = new JArray();
		foreach (var (cid, body) in EnumeratePlayers()) {
			var glow = body.GetStatus<LampGlowStatus>();
			if (glow.RemainingSeconds <= 0f) continue;
			glows.Add(new JObject {
				["cid"] = cid,
				["rem"] = glow.RemainingSeconds,
				["stk"] = glow.Stacks,
			});
		}

		return new JObject {
			["lamps"] = RunStats.LampsEaten,
			["mines"] = RunStats.MinesTriggered,
			["shrines"] = shrines,
			["glows"] = glows,
		};
	}

	private static void ApplyJoinSnapshot(JObject? snapshot) {
		if (snapshot is null) return;

		RunStats.LampsEaten = snapshot.Value<int?>("lamps") ?? 0;
		RunStats.MinesTriggered = snapshot.Value<int?>("mines") ?? 0;

		DepletedShrines.Clear();

		if (snapshot["shrines"] is JArray shrines)
			foreach (var item in shrines) {
				if (item is not JObject obj) continue;

				var pos = new Vector2(obj.Value<float?>("x") ?? 0f, obj.Value<float?>("y") ?? 0f);
				DepletedShrines.Add(pos);

				var station = FindNearest(pos, ActiveStations);
				if (station != null) station.ApplyDepletedVisual();
			}

		if (snapshot["glows"] is JArray glows)
			foreach (var item in glows) {
				if (item is not JObject obj) continue;

				var cid = obj.Value<uint?>("cid") ?? 0u;
				if (!TryGetBodyByClientId(cid, out var body) || body == null) continue;

				var glow = body.GetStatus<LampGlowStatus>();
				glow.RemainingSeconds = obj.Value<float?>("rem") ?? 0f;
				glow.Stacks = obj.Value<int?>("stk") ?? 0;
			}
	}

	private static T? FindNearest<T>(Vector2 pos, List<T> list, float maxDist = 1.5f) where T : MonoBehaviour {
		T? best = null;
		var bestSq = maxDist * maxDist;

		foreach (var obj in list) {
			if (obj == null) continue;

			var sq = ((Vector2) obj.transform.position - pos).sqrMagnitude;
			if (sq <= bestSq) {
				bestSq = sq;
				best = obj;
			}
		}

		return best;
	}

	public static uint GetLocalClientId() {
		if (!MultiplayerApi.IsRunning) return 0u;
		_localPlayerMember ??= MultiplayerApi.FindKrokMpMember("NetPlayer", "LOCAL_PLAYER");

		var localPlayer = ReadMember(_localPlayerMember, null);
		if (localPlayer == null) return 0u;

		_playerIdMember ??= MultiplayerApi.FindKrokMpMember(localPlayer.GetType(), "clientId");
		return ExtractUInt(ReadMember(_playerIdMember, localPlayer));
	}

	public static uint GetClientIdFromBody(Body body) {
		if (!MultiplayerApi.IsRunning || body == null) return 0u;

		foreach (var (cid, playerBody) in EnumeratePlayers())
			if (playerBody == body)
				return cid;

		return GetLocalClientId();
	}

	public static bool TryGetBodyByClientId(uint clientId, out Body? body) {
		body = null;

		if (!MultiplayerApi.IsRunning || clientId == 0u) {
			var ok = CUCoreUtils.TryGetBody(out var local);
			body = local;
			return ok;
		}

		foreach (var (cid, plrBody) in EnumeratePlayers())
			if (cid == clientId) {
				body = plrBody;
				return true;
			}

		return false;
	}

	public static IReadOnlyList<(uint ClientId, Body Body)> EnumeratePlayers() {
		var frame = Time.frameCount;
		if (_cachedPlayersFrame == frame)
			return CachedPlayers;

		_cachedPlayersFrame = frame;
		CachedPlayers.Clear();

		if (!MultiplayerApi.IsRunning) {
			if (CUCoreUtils.TryGetBody(out var local) && local != null)
				CachedPlayers.Add((0u, local));

			return CachedPlayers;
		}

		_scavPlayerType ??= MultiplayerApi.ResolveKrokMpType("NetPlayer");
		if (_scavPlayerType == null) return CachedPlayers;

		_playersDictMember ??= MultiplayerApi.FindKrokMpMember(_scavPlayerType, "ClientIdToPlayerDict");
		if (ReadMember(_playersDictMember, null) is not IDictionary dict) return CachedPlayers;

		foreach (DictionaryEntry entry in dict) {
			if (entry.Value is null) continue;

			_playerBodyMember ??= MultiplayerApi.FindKrokMpMember(entry.Value.GetType(), "body");
			if (ReadMember(_playerBodyMember, entry.Value) is not Body body || body == null) continue;

			CachedPlayers.Add((ExtractUInt(entry.Key), body));
		}

		return CachedPlayers;
	}

	private static object? ReadMember(MemberInfo? member, object? instance) => member switch {
		FieldInfo f => f.GetValue(instance),
		PropertyInfo {CanRead: true} p => p.GetValue(instance),
		_ => null,
	};

	private static uint ExtractUInt(object? val) {
		switch (val) {
			case null:
				return 0u;
			case IConvertible:
				return Convert.ToUInt32(val);
		}

		var idField = val.GetType().GetField("id", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (idField != null && idField.GetValue(val) is IConvertible conv)
			return Convert.ToUInt32(conv);

		return 0u;
	}
}
