using HarmonyLib;
using TonnyOverhaul.Core;
using TonnyOverhaul.Core.Net;
using TonnyOverhaul.Features.Bioluminescence;

namespace TonnyOverhaul.Patches;

[HarmonyPatch]
public static class WorldResetPatch {
	[HarmonyPatch(typeof(WorldGeneration), "Start"), HarmonyPrefix]
	private static void ResetBeforeLoad() {
		if (NetPlayers.IsAuthority)
			RunStats.Reset();
		CaveLampStationNet.ResetWorldState();
		NetPlayers.ResetCache();
	}

	[HarmonyPatch(typeof(WorldGeneration), "Clear"), HarmonyPrefix]
	private static void ClearLayerState() {
		CaveLampStationNet.ResetWorldState();
		NetPlayers.ResetCache();
	}
}
