using CUCoreLib.Helpers;
using TonnyOverhaul.Core;

namespace TonnyOverhaul.Features.Vitals;

public static class Vitals {
	internal static void ResetVitals(Body? body) {
		if (body == null || !body.IsTonny()) return;

		body.bloodVolume = ToStatus.MaxFluidVolume;
		body.GetStatus<ToStatus>().Heal();
	}
}
