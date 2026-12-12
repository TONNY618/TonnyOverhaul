using System;
using System.Collections.Generic;
using CUCoreLib.Networking;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace TonnyOverhaul.Core.Net;

public static class NetSfx {
	private const string Channel = "tonnyoverhaul.sfx";
	private static readonly Dictionary<string, Func<AudioClip?>> CustomClips = new();

	public static void RegisterNet() {
		MultiplayerApi.RegisterHandler(Channel, payload => {
			if (payload is not JObject obj) return;

			var id = obj.Value<string>("id");
			if (string.IsNullOrWhiteSpace(id)) return;

			var hasPos = obj.Value<bool?>("hasPos") ?? false;
			var pos = new Vector2(obj.Value<float?>("x") ?? 0f, obj.Value<float?>("y") ?? 0f);

			if (CustomClips.TryGetValue(id!, out var getter)) {
				var clip = getter();
				if (clip == null) return;
				if (hasPos)
					Sound.Play(clip, pos);
				else
					AssetStore.AudioSource.PlayOneShot(clip);
				return;
			}

			Sound.Play(id, pos, !hasPos);
		});
	}

	public static void RegisterClip(string key, Func<AudioClip?> clipGetter) => CustomClips[key] = clipGetter;

	public static void Play(string idOrClipKey, Vector2? worldPos = null) {
		MultiplayerApi.BroadcastEverywhere(Channel, new JObject {
			["id"] = idOrClipKey,
			["hasPos"] = worldPos.HasValue,
			["x"] = worldPos?.x ?? 0f,
			["y"] = worldPos?.y ?? 0f,
		});
	}

	public static void PlayCustomLampSound(Vector2? worldPos) => Play("custom_lamp", worldPos);

	public static void PlaySoundEverywhere(string clipName, Vector2 worldPos) => Play(clipName, worldPos);
}
