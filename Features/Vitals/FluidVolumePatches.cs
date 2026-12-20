using CUCoreLib.Helpers;
using HarmonyLib;
using TonnyOverhaul.Core;
using UnityEngine;

namespace TonnyOverhaul.Features.Vitals;

[HarmonyPatch]
internal static class FluidVolumePatches {
	[HarmonyPatch(typeof(Body), nameof(Body.bloodToLitersBody)), HarmonyPrefix]
	private static bool BloodToLitersBodyPref(Body __instance, float amount, ref float __result) {
		if (!__instance.IsTonny()) return true;

		__result = ToStatus.ToLitersBody(amount);
		return false;
	}

	[HarmonyPatch(typeof(Body), nameof(Body.bloodVolumePercentage), MethodType.Getter), HarmonyPrefix]
	private static bool BloodVolumePercentagePref(Body __instance, ref float __result) {
		if (!__instance.IsTonny()) return true;

		__result = Mathf.Clamp01(__instance.bloodVolume / ToStatus.MaxFluidVolume);
		return false;
	}

	[HarmonyPatch(typeof(Body), nameof(Body.HandleCirculation)), HarmonyPrefix, HarmonyPostfix]
	private static void ClampFluidVolumes(Body __instance) {
		if (!__instance.IsTonny()) return;

		__instance.bloodVolume = Mathf.Clamp(__instance.bloodVolume, 0f, ToStatus.MaxFluidVolume);

		var status = __instance.GetStatus<ToStatus>();
		status.CryoliteVolume = Mathf.Clamp(status.CryoliteVolume, 0f, ToStatus.MaxFluidVolume);
	}

	[HarmonyPatch(typeof(Body), nameof(Body.Heal)), HarmonyPostfix]
	private static void HealPost(Body __instance) {
		if (!__instance.IsTonny()) return;

		__instance.bloodVolume = ToStatus.MaxFluidVolume;
		__instance.GetStatus<ToStatus>().Heal();
	}

	[HarmonyPatch(typeof(Item), nameof(Item.DrawBlood)), HarmonyPrefix]
	private static bool DrawBloodPref(WaterContainerItem wat, Limb limb, Item item) {
		if (wat == null || limb == null || limb.body == null || !limb.IsTonny()) return true;
		var body = limb.body;

		if (body.bloodVolume <= 0f) return false;

		var amount = Mathf.Min(wat.SpaceLeft, body.bloodVolume * 25f);
		if (amount <= 0f) return false;

		if (WoundView.view != null)
			WoundView.view.AddImageToLimb(limb, Resources.Load<Sprite>("Special/injectionWound"), flip: false);

		body.bloodVolume = Mathf.Clamp(body.bloodVolume - amount / 25, 0f, ToStatus.MaxFluidVolume);
		Sound.Play("syringe", body.transform.position);
		wat.AddLiquid("redblood", amount);

		if (item != null && item.TryGetParentContainer(out var container) &&
		    (container.AboveHoldingWeight() || item.totalWeight > container.maxWeightPerItem))
			container.UnloadItem(item);

		return false;
	}
}
