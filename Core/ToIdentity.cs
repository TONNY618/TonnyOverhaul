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

	extension(Limb? limb) {
		public bool IsTonny() => limb != null && limb.body.IsTonny();

		public bool IsCyber() {
			if (limb == null || limb.body == null || !limb.IsTonny()) return false;

			var limbs = limb.body.limbs;
			if (limbs is null || limbs.Length < 9) return false;

			return limb == limbs[0] || limb == limbs[6] || limb == limbs[7] || limb == limbs[8];
		}
	}

	public static void Initialize(Body body) {
		if (body == null) return;

		var status = body.GetStatus<ToStatus>();
		status.IsTonny = true;
		status.CryoliteVolume = ToStatus.MaxFluidVolume;

		body.charType = CharType;
		SetQuirks(body);
		body.bloodVolume = ToStatus.MaxFluidVolume;

		body.skills ??= new Skills();
		body.skills.Setup(CharType);
	}

	public static void SetQuirks(Body body) => body.hasFur = false;
}
