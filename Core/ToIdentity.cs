using BepInEx.Bootstrap;
using CUCoreLib.Helpers;
using CUCoreLib.Networking;

namespace TonnyOverhaul.Core;

public static class ToIdentity {
	public const int CharType = 3;
	public const string KrokMpId = "CasualtiesMP";

	public static bool HasMp => Chainloader.PluginInfos.ContainsKey(KrokMpId) || MultiplayerApi.IsAvailable;

	public static bool IsTonny(this Body? body) {
		if (body == null) return false;
		if (body.charType == CharType) return true;

		return body.GetStatus<ToStatus>().IsTonny;
	}

	public static bool IsTonny(this Limb? limb) => limb != null && limb.body.IsTonny();

	public static void Initialize(Body body) {
		if (body == null) return;

		body.GetStatus<ToStatus>().IsTonny = true;

		body.charType = CharType;
		body.hasFur = false;

		body.skills ??= new Skills();
		body.skills.Setup(CharType);
	}
}
