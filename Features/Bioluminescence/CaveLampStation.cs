using System;
using CUCoreLib.Helpers;
using CUCoreLib.Networking;
using TonnyOverhaul.Core.Net;
using TonnyOverhaul.Features.GlassShards;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TonnyOverhaul.Features.Bioluminescence;

public class CaveLampStation : MonoBehaviour {
	private BuildingEntity _building = null!;
	private Light2D? _light;

	public bool IsDepleted {get; private set;}

	private void Awake() {
		_building = GetComponent<BuildingEntity>();

		var lightObj = new GameObject("BuildingLight");
		lightObj.transform.SetParent(transform, false);

		_light = lightObj.AddComponent<Light2D>();
		_light.lightType = Light2D.LightType.Point;
		_light.color = new Color(1f, 0.95f, 0.7f);
		_light.intensity = 1f;
		_light.falloffIntensity = 0.5f;
		_light.pointLightInnerRadius = 0.5f;
		_light.pointLightOuterRadius = 20f;
	}

	private void OnEnable() {
		if (!CaveLampStationNet.ActiveStations.Contains(this))
			CaveLampStationNet.ActiveStations.Add(this);

		foreach (var pos in CaveLampStationNet.DepletedShrines) {
			if (((Vector2) transform.position - pos).sqrMagnitude <= 2.25f) {
				ApplyDepletedVisual();
				break;
			}
		}
	}

	private void OnDisable() => CaveLampStationNet.ActiveStations.Remove(this);

	public void OnUse() {
		if (IsDepleted) return;

		CaveLampStationNet.RequestUseShrine(transform.position);
	}

	internal void MarkDepletedHost() => IsDepleted = true;

	internal void ApplyDepletedVisual() {
		IsDepleted = true;

		if (_light != null)
			_light.intensity = 0.25f;

		if (TryGetComponent<UsableObject>(out var usable))
			Destroy(usable);
	}

	private void OnDestroy() {
		if (_building == null || _building.GetHealth() >= 0.5f ||
		    WorldGeneration.world != null && WorldGeneration.world.generatingWorld) return;

		Sound.Play("bulbbreak", transform.position);

		if (!NetPlayers.IsAuthority) return;

		foreach (var (_, plr) in NetPlayers.EnumeratePlayers()) {
			if (Vector2.Distance(transform.position, plr.transform.position) > 3f) continue;

			var head = Array.Find(plr.limbs, l => l.isHead);
			if (head == null || head.dismembered) continue;

			MultiplayerApi.Apply(head, "skinHealth", -15f);
			MultiplayerApi.Apply(head, "pain", 25f);
			GlassShardsNet.ApplyGlassShards(head, shrapnelDelta: 2, irritationSeconds: 10f);
		}
	}
}
