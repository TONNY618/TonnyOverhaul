using CUCoreLib.Helpers;
using CUCoreLib.Registries;
using HarmonyLib;
using TonnyOverhaul.Core;
using TonnyOverhaul.Core.Helpers;
using TonnyOverhaul.Core.Net;
using TonnyOverhaul.Features.Bioluminescence;
using TonnyOverhaul.Features.GlassShards;
using UnityEngine;

namespace TonnyOverhaul.Patches;

[HarmonyPatch(typeof(Body), "HandleVariableUpdates")]
internal static class BodyStatusPatches {
	[HarmonyPostfix]
	private static void UpdateStatuses(Body __instance) {
		if (__instance == null ||
		    WorldGeneration.world == null || WorldGeneration.world.generatingWorld || WorldGeneration.world.cutsceneActive) return;

		var glow = __instance.GetStatus<LampGlowStatus>();

		var maxStacks = PluginConfig.MaxGlowStacks;
		if (maxStacks > 0 && glow.Stacks > maxStacks)
			glow.Stacks = maxStacks;

		if (glow.RemainingSeconds > 0f)
			glow.RemainingSeconds = Mathf.Max(0f, glow.RemainingSeconds - Time.deltaTime);

		var hasGlow = glow.RemainingSeconds > 0f;
		var showLight = hasGlow && PluginConfig.EnableLampGlowLight;

		if (showLight || glow.WasActiveLastFrame) {
			SyncLampVisual(__instance, showLight ? glow.RemainingSeconds : 0f);
			glow.WasActiveLastFrame = showLight;
		}

		using (CCLBody.Use(__instance)) {
			CCLBody.MaxSpeed = hasGlow ? 1.5f : 0f;
			CCLBody.HeartRate = hasGlow ? 15f : 0f;
		}

		if (!PauseHandler.paused && CUCoreUtils.TryGetBody(out var localBody) && __instance == localBody && !InputHelpers.IsTypingInUi()) {
			if (Input.GetKeyDown(PluginConfig.PulseKey) && AssetStore.CustomSound != null)
				NetSfx.PlayCustomLampSound(localBody.transform.position);

			if (Input.GetKeyDown(PluginConfig.InspectGlowKey))
				CUCoreUtils.ShowAlert(hasGlow
					? string.Format(LocaleRegistry.Get("other", "toInspectGlow", "Glow: {0}s (stacks: {1}). Total lamps eaten: {2}."), glow.RemainingSeconds.ToString("0.0"), glow.Stacks, RunStats.LampsEaten)
					: LocaleRegistry.Get("other", "toInspectGlowNone", "No active glow."));

			if (Input.GetKeyDown(PluginConfig.InspectMinesTriggeredKey))
				CUCoreUtils.ShowAlert(RunStats.MinesTriggered.ToString());
		}

		if (__instance.limbs == null) return;

		foreach (var limb in __instance.limbs) {
			if (limb == null) continue;

			if (!limb.TryGetStatus<GlassShardsLimbStatus>(out var shards) || shards.IrritationTimer <= 0f)
				continue;

			shards.IrritationTimer = Mathf.Max(0f, shards.IrritationTimer - Time.deltaTime);

			if (NetPlayers.IsAuthority)
				limb.pain += 2f * Time.deltaTime;
		}
	}

	private static void SyncLampVisual(Body body, float remainingSeconds) {
		var controller = body.transform.GetComponentInChildren<LampGlowController>();
		if (remainingSeconds > 0f) {
			if (controller == null) {
				var lightObj = new GameObject("LampGlowEffect");
				lightObj.transform.SetParent(body.transform, false);
				lightObj.transform.localPosition = Vector3.zero;
				controller = lightObj.AddComponent<LampGlowController>();
			}
			controller.SetFromStatus(remainingSeconds);
		} else if (controller != null) {
			controller.DisableLight();
		}
	}
}
