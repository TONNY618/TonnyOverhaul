using HarmonyLib;
using TonnyOverhaul.Core;
using TonnyOverhaul.Core.Net;
using UnityEngine;

namespace TonnyOverhaul.Features.Cybernetics;

[HarmonyPatch]
internal static class HydroPatches {
	[HarmonyPatch(typeof(ItemInfo), nameof(ItemInfo.ActuallyUsableOnLimb)), HarmonyPostfix]
	private static void ActuallyUsableOnLimbPost(Item? item, ref bool __result) {
		if (!__result || item == null || !HydroModule.ItemIds.Contains(item.id)) return;

		var cam = PlayerCamera.main;
		var body = cam != null ? cam.body : null;
		if (body == null || !body.IsTonny()) __result = false;
	}

	[HarmonyPatch(typeof(Limb), nameof(Limb.SkinHealRate), MethodType.Getter), HarmonyPostfix]
	private static void NoNaturalRegenPost(Limb __instance, ref float __result) {
		if (__instance.IsCyber()) __result = 0f;
	}

	[HarmonyPatch(typeof(Limb), "Update"), HarmonyPrefix]
	private static void NoOrganicHealPref(Limb __instance) {
		if (__instance.IsCyber()) __instance.skinHealAmount = 0f;
	}

	[HarmonyPatch(typeof(Limb), "Update"), HarmonyPostfix]
	private static void LiquidDamagePost(Limb __instance) {
		if (!NetPlayers.IsAuthority ||
		    !__instance.IsCyber() || __instance.dismembered || __instance.skinHealth >= 80f) return;

		var world = WorldGeneration.world;
		var fluids = FluidManager.main;
		if (world == null || fluids == null || world.generatingWorld || world.cutsceneActive) return;

		var pos = world.WorldToBlockPos(__instance.transform.position);
		if (pos.x < 0 || pos.y < 0 || pos.x >= world.width || pos.y >= world.height) return;

		var liquid = fluids.GetLiquid(pos.x, pos.y);
		if (liquid is 0 or 3 or 6) return;

		var breach = Mathf.Clamp01((100f - __instance.skinHealth) * 0.01f);
		var dt = Time.deltaTime;

		__instance.muscleHealth = Mathf.Clamp(__instance.muscleHealth - dt * (1.5f + 6f * breach), 0f, 100f);
		__instance.pain = Mathf.Clamp(__instance.pain + dt * (8f + 24f * breach), 0f, 100f);
		__instance.body.temperature += dt * 0.05f * breach;
	}

	[HarmonyPatch(typeof(MinigameBase), "EndMinigame"), HarmonyPrefix]
	private static void FlushHydroRepairPref(MinigameBase __instance) {
		if (__instance != null && __instance.currentMinigame is HydroMinigame hydro) hydro.FlushPendingRepair();
	}
}
