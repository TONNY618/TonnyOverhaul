using System.Collections;
using CUCoreLib.Helpers;
using CUCoreLib.Networking;
using TonnyOverhaul.Core;
using TonnyOverhaul.Core.Net;
using TonnyOverhaul.Features.Bioluminescence;
using TonnyOverhaul.Features.GlassShards;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TonnyOverhaul.Features.Traps;

public class LightMineTrap : MonoBehaviour {
	public float triggerDistance = 4.5f;
	public float armDelay = 0.5f;
	public float effectRadius = 6f;

	private BuildingEntity _building = null!;
	private Light2D? _light;
	private bool _armed;
	private bool _detonated;

	private float CurrentDistance => PluginConfig.TrapDifficulty switch {
		0 => triggerDistance * 0.75f,
		2 => triggerDistance * 1.25f,
		_ => triggerDistance,
	};

	private float CurrentDelay => PluginConfig.TrapDifficulty switch {
		0 => armDelay * 2f,
		2 => armDelay * 0.5f,
		_ => armDelay,
	};

	private void Awake() {
		_building = GetComponent<BuildingEntity>();

		var lightObj = new GameObject("TrapLight");
		lightObj.transform.SetParent(transform, false);

		_light = lightObj.AddComponent<Light2D>();
		_light.lightType = Light2D.LightType.Point;
		_light.color = new Color(1f, 0.85f, 0.35f);
		_light.intensity = 0.7f;
		_light.pointLightInnerRadius = 0.3f;
		_light.pointLightOuterRadius = 8f;
	}

	private void OnEnable() {
		if (!LightMineTrapNet.ActiveMines.Contains(this))
			LightMineTrapNet.ActiveMines.Add(this);
	}

	private void OnDisable() => LightMineTrapNet.ActiveMines.Remove(this);

	private void Start() {
		if (WorldGeneration.world == null || _light == null)
			enabled = false;
	}

	private void Update() {
		if (!NetPlayers.IsAuthority || _detonated || _armed ||
		    WorldGeneration.world.generatingWorld) return;

		foreach (var (_, player) in NetPlayers.EnumeratePlayers()) {
			if (!player.alive ||
			    Vector2.Distance(transform.position, player.transform.position) > CurrentDistance ||
			    Physics2D.Linecast(transform.position, player.transform.position, LayerMask.GetMask("Ground"))) continue;

			_armed = true;
			LightMineTrapNet.BroadcastMineArm(transform.position);
			break;
		}
	}

	internal void BeginArmClientVisuals() {
		if (_detonated) return;

		_armed = true;
		StartCoroutine(ArmAndDetonateRoutine());
	}

	private IEnumerator ArmAndDetonateRoutine() {
		Sound.Play("mine", transform.position);

		var elapsed = 0f;
		while (elapsed < CurrentDelay && !_detonated) {
			elapsed += Time.deltaTime;

			_light!.color = new Color(1f, 0.35f, 0.2f);
			_light.intensity = Mathf.PingPong(elapsed * 20f, 1f) > 0.5f ? 2.5f : 0f;

			yield return null;
		}

		if (_detonated || !NetPlayers.IsAuthority) yield break;

		ApplyMineDamageOnAuthority();
		LightMineTrapNet.BroadcastMineDetonate(transform.position);
	}

	private void OnDestroy() {
		if (_detonated || _building == null ||
		    WorldGeneration.world.generatingWorld ||
		    _building.GetHealth() >= 0.5f) return;

		_detonated = true;
		PlayBreakEffectsLocal();

		if (NetPlayers.IsAuthority)
			ApplyMineDamageOnAuthority();
	}

	internal void ExecuteDetonateVisualsAndDestroy() {
		if (_detonated) return;
		_detonated = true;

		PlayBreakEffectsLocal();
		Destroy(gameObject);
	}

	private void PlayBreakEffectsLocal() {
		Sound.Play("bulbbreak", transform.position);
		Instantiate(Resources.Load<GameObject>("DustBig"), transform.position, Quaternion.identity);

		if (PlayerCamera.main != null && CUCoreUtils.TryGetBody(out var local) &&
		    Vector2.Distance(transform.position, local.transform.position) <= effectRadius * 2f)
			PlayerCamera.main.shaker.Shake(120f);
	}

	private void ApplyMineDamageOnAuthority() {
		RunStats.MinesTriggered += 1;
		RunStats.BroadcastStats();

		foreach (var (cid, player) in NetPlayers.EnumeratePlayers()) {
			if (!player.alive ||
			    Vector2.Distance(transform.position, player.transform.position) > effectRadius ||
			    Physics2D.Linecast(transform.position, player.transform.position, LayerMask.GetMask("Ground"))) continue;

			var impulse = ((Vector2) player.transform.position - (Vector2) transform.position).normalized * 400f;
			MultiplayerApi.Apply(player, "happiness", -6f);
			LightMineTrapNet.BroadcastMineHitFeedback(cid, impulse);
			LampGlowNet.GrantLampGlow(player, seconds: 20f, stacks: 1, countEaten: false);

			var limb = player.GetClosestLimb(transform.position);
			if (limb == null || limb.dismembered) continue;

			var armor = limb.GetArmorReduction();
			limb.DamageWearables(0.2f);
			MultiplayerApi.Apply(limb, "skinHealth", -(20f / armor));
			MultiplayerApi.Apply(limb, "pain", 30f / armor);
			MultiplayerApi.Apply(limb, "bleedAmount", 6f / armor);
			GlassShardsNet.ApplyGlassShards(limb, shrapnelDelta: 5, irritationSeconds: 10f);
		}
	}
}
