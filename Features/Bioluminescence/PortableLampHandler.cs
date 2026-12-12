using System;
using CUCoreLib.Helpers;
using CUCoreLib.Networking;
using CUCoreLib.Registries;
using TonnyOverhaul.Core;
using TonnyOverhaul.Core.Net;
using TonnyOverhaul.Features.GlassShards;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Random = UnityEngine.Random;

namespace TonnyOverhaul.Features.Bioluminescence;

public class PortableLampHandler : MonoBehaviour {
	private Item _item = null!;
	private Light2D _light2D = null!;
	private AudioSource _humAudio = null!;
	private float _flickerTimer;

	private void Awake() {
		_item = GetComponent<Item>();

		_humAudio = gameObject.AddComponent<AudioSource>();
		_humAudio.spatialBlend = 1f;
		_humAudio.minDistance = 1f;
		_humAudio.maxDistance = 5f;
		_humAudio.loop = true;
		_humAudio.playOnAwake = false;
		_humAudio.volume = 3f;
		_humAudio.clip = AssetStore.CustomSound;
	}

	private void Start() {
		_light2D = GetComponentInChildren<Light2D>();
		if (_light2D != null && _humAudio != null) return;
		enabled = false;
	}

	private void Update() {
		switch (_item.condition) {
			case > 0f and <= 0.3f: {
				_flickerTimer -= Time.deltaTime;

				if (_flickerTimer > 0f) return;

				_light2D.enabled = !_light2D.enabled;
				_flickerTimer = Random.Range(0.05f, 0.25f);

				if (!_humAudio.isPlaying)
					_humAudio.Play();

				return;
			}
			case > 0.3f:
				_light2D.enabled = true;
				break;
			case <= 0f:
				_light2D.enabled = false;
				break;
		}

		if (_humAudio.isPlaying)
			_humAudio.Stop();
	}

	private void OnCollisionEnter2D(Collision2D collision) {
		if (collision.relativeVelocity.magnitude < 25f) return;

		if (_item.condition <= 0f) return;

		Sound.Play("bulbbreak", transform.position);
		_item.condition -= 0.1f;

		if (_item.condition > 0f) return;

		_light2D.enabled = false;
		_humAudio.Stop();

		if (NetPlayers.IsAuthority) {
			foreach (var (_, player) in NetPlayers.EnumeratePlayers()) {
				if (Vector2.Distance(transform.position, player.transform.position) <= 3f)
					HurtPlayer(player);
			}
		} else if (CUCoreUtils.TryGetBody(out var local) &&
		           Vector2.Distance(transform.position, local.transform.position) <= 3f) {
			HurtPlayer(local);
		}
	}

	private static void HurtPlayer(Body player) {
		MultiplayerApi.Apply(player, "happiness", -10f);

		if (CUCoreUtils.TryGetBody(out var local) && player == local) {
			CUCoreUtils.ShowAlert(LocaleRegistry.Get("other", "toLampShattered", "The lamp shattered in front of you!"));
			MoodleRegistry.AddMoodle(
				intensity: 1,
				iconId: "pain",
				name: LocaleRegistry.Get("moodle", "toShatteredGlass", "Shattered Glass"),
				description: LocaleRegistry.Get("moodle", "toShatteredGlassdsc", "A lamp burst right in your face."),
				critical: false,
				important: false,
				key: "tonnyoverhaul.shattered",
				holdSeconds: 4f
			);
		}

		var head = Array.Find(player.limbs, l => l.isHead);
		if (head == null || head.dismembered) return;

		MultiplayerApi.Apply(head, "skinHealth", -10f);
		MultiplayerApi.Apply(head, "muscleHealth", -1f);
		MultiplayerApi.Apply(head, "pain", 20f);
		MultiplayerApi.Apply(head, "bleedAmount", 5f);
		GlassShardsNet.ApplyGlassShards(head, shrapnelDelta: 1, irritationSeconds: 0f);
	}

	private void OnDestroy() {
		if (_humAudio != null)
			_humAudio.Stop();
	}
}
