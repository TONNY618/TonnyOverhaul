using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using CUCoreLib.Helpers;
using CUCoreLib.Networking;
using UnityEngine;

namespace TonnyOverhaul.Core.Net;

public static class NetPlayers {
	private static Type? _scavPlayerType;
	private static MemberInfo? _localPlayerMember;
	private static MemberInfo? _playersDictMember;
	private static MemberInfo? _playerIdMember;
	private static MemberInfo? _playerBodyMember;

	private static int _cachedPlayersFrame = -1;
	private static readonly List<(uint ClientId, Body Body)> CachedPlayers = [];

	public static bool IsAuthority => !MultiplayerApi.IsRunning || MultiplayerApi.IsServer;

	public static void ResetCache() {
		_cachedPlayersFrame = -1;
		CachedPlayers.Clear();
	}

	public static uint GetLocalClientId() {
		if (!MultiplayerApi.IsRunning) return 0u;
		_localPlayerMember ??= MultiplayerApi.FindKrokMpMember("NetPlayer", "LOCAL_PLAYER");

		var localPlayer = ReadMember(_localPlayerMember, null);
		if (localPlayer is null) return 0u;

		_playerIdMember ??= MultiplayerApi.FindKrokMpMember(localPlayer.GetType(), "clientId");
		return ExtractUInt(ReadMember(_playerIdMember, localPlayer));
	}

	public static uint GetClientIdFromBody(Body body) {
		if (!MultiplayerApi.IsRunning || body == null) return 0u;

		return TryGetClientIdFromBody(body, out var cid) ? cid : GetLocalClientId();
	}

	public static bool TryGetClientIdFromBody(Body? body, out uint clientId) {
		clientId = 0u;
		if (body == null) return false;

		if (!MultiplayerApi.IsRunning) {
			clientId = 0u;
			return true;
		}

		foreach (var (cid, playerBody) in EnumeratePlayers())
			if (playerBody == body) {
				clientId = cid;
				return true;
			}

		return false;
	}

	public static bool TryGetBodyByClientId(uint clientId, out Body? body) {
		body = null;

		if (!MultiplayerApi.IsRunning) {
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
			if (CUCoreUtils.TryGetBody(out var local) && local != null) CachedPlayers.Add((0u, local));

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
