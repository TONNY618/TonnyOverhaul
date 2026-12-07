using HarmonyLib;
using TonnyOverhaul.Core;

namespace TonnyOverhaul.Patches;

[HarmonyPatch(typeof(WorldGeneration), "Start")]
public static class WorldResetPatch {
	[HarmonyPrefix]
	private static void ResetBeforeLoad() => RunStats.Reset();
}
