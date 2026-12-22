using System.Collections.Generic;
using HarmonyLib;
using TonnyOverhaul.Core;
using UnityEngine;

namespace TonnyOverhaul.Features.Character;

[HarmonyPatch]
internal static class CharPatches {
	[HarmonyPatch(typeof(PlayerCamera), nameof(PlayerCamera.SpawnCharacter)), HarmonyPrefix]
	private static bool SpawnCharacterPref(ref int chr, out bool __state) {
		__state = chr == ToIdentity.CharType;

		if (chr == ToIdentity.CharType) chr = 0;

		return true;
	}

	[HarmonyPatch(typeof(PlayerCamera), nameof(PlayerCamera.SpawnCharacter)), HarmonyPostfix]
	private static void SpawnCharacterPost(GameObject __result, bool __state) {
		if (__result == null) return;

		var body = __result.GetComponentInChildren<Body>();
		if (body == null) return;

		if (__state) ToIdentity.Initialize(body);
		CharNet.NotifyLocalSpawn(body, __state);
	}

	[HarmonyPatch(typeof(WorldGeneration), "Start"), HarmonyPrefix]
	private static void ExpandPodPref(WorldGeneration __instance) {
		if (__instance.podImages is null || __instance.podImages.Length != 6) return;

		var old = __instance.podImages;
		__instance.podImages = [old[0], old[1], old[2], old[0], old[3], old[4], old[5], old[3]];
	}

	[HarmonyPatch(typeof(MenuExperimentBlink), "Start"), HarmonyPrefix]
	private static void MenuBlinkPref(out int? __state) {
		var lastChar = PlayerPrefs.GetInt("lastchar", 0);
		if (lastChar >= 3) {
			__state = lastChar;
			PlayerPrefs.SetInt("lastchar", 0);
		} else {
			__state = null;
		}
	}

	[HarmonyPatch(typeof(MenuExperimentBlink), "Start"), HarmonyPostfix]
	private static void MenuBlinkPost(int? __state) {
		if (__state.HasValue) PlayerPrefs.SetInt("lastchar", __state.Value);
	}

	[HarmonyPatch(typeof(Body), "Start"), HarmonyPostfix]
	private static void BodyStartPost(Body __instance) {
		if (__instance == null) return;

		if (!__instance.IsTonny() && CharNet.ShouldBeTonny(__instance)) ToIdentity.Initialize(__instance);

		if (__instance.IsTonny()) ToIdentity.SetQuirks(__instance);
	}

	[HarmonyPatch(typeof(Skills), nameof(Skills.BaseSkills)), HarmonyPrefix]
	private static bool BaseSkillsPref(int chr, ref int[] __result) {
		if (chr != ToIdentity.CharType) return true;

		__result = [6, 7, 13];
		return false;
	}

	[HarmonyPatch(typeof(Skills), nameof(Skills.BaseMultipliers)), HarmonyPrefix]
	private static bool BaseMultipliersPref(int chr, ref float[] __result) {
		if (chr != ToIdentity.CharType) return true;

		__result = [0.75f, 0.75f, 1f];
		return false;
	}

	[HarmonyPatch(typeof(PlayerCamera), nameof(PlayerCamera.SwitchHands)), HarmonyPrefix]
	private static bool SwitchHandsPref(PlayerCamera __instance) {
		if (__instance.body == null || !__instance.body.IsTonny()) return true;

		__instance.PlayUISound(PlayerCamera.UISoundType.Click);
		__instance.body.handSlot = __instance.body.handSlot == 0 ? 1 : 0;
		__instance.handSwapImage.sprite = __instance.handSwapSprites[__instance.body.handSlot];
		return false;
	}

	[HarmonyPatch(typeof(WoundView), nameof(WoundView.SetCharDetails)), HarmonyPostfix]
	private static void SetCharDetailsPost(WoundView __instance) {
		if (__instance.body == null || !__instance.body.IsTonny()) return;

		if (__instance.versionText != null) __instance.versionText.text = "QUASARIUM v68.08";
	}

	[HarmonyPatch(typeof(Locale), nameof(Locale.GetCharacter), typeof(string), typeof(int)), HarmonyPrefix]
	private static bool GetCharListPref(string str, int chr, ref List<string> __result) {
		if (!LocaleExtender.TryResolveCharLines(str, chr, out var lines)) return true;

		__result = lines;
		return false;
	}

	[HarmonyPatch(typeof(Locale), nameof(Locale.GetCharacter), typeof(string), typeof(int), typeof(int)), HarmonyPrefix]
	private static bool GetCharIndexPref(string str, int chr, int index, ref string __result) {
		if (index < 0) return true;
		if (!LocaleExtender.TryResolveCharLines(str, chr, out var lines)) return true;

		__result = index < lines.Count ? lines[index] : "";
		return false;
	}

	[HarmonyPatch(typeof(Locale), nameof(Locale.GetPauseQuote), typeof(string)), HarmonyPrefix]
	private static bool GetPauseQuotePref(string type, ref string __result) {
		if (!LocaleExtender.TryGetPauseQuote(type, out var quote)) return true;

		__result = quote;
		return false;
	}
}
