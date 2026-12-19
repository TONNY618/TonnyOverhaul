using CUCoreLib.Data;

namespace TonnyOverhaul.Core;

[StatusOptions(Key = "tonnyoverhaul.tonnyStatus", SaveEnabled = true)]
public sealed class ToStatus : BodyStatus {
	public bool IsTonny;
	public float CryoliteVolume = 100f;
	public float PumpHeartRate = 70f;
	public float PumpFibrillationProgress;
	public bool PumpFibrillationForced;
}
