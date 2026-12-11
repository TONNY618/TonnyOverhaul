using HarmonyLib;
using TonnyOverhaul.Core;

namespace TonnyOverhaul.Patches;

[HarmonyPatch]
public static class WorldResetPatch {
	[HarmonyPatch(typeof(WorldGeneration), "Start"), HarmonyPrefix]
	private static void ResetBeforeLoad() => RunStats.Reset();

	[HarmonyPatch(typeof(WorldGeneration), "Clear"), HarmonyPrefix]
	private static void ClearLayerState() => ModNet.ResetWorldState();
}
