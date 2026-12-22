using CUCoreLib.Data;
using Newtonsoft.Json;
using UnityEngine;

namespace TonnyOverhaul.Core;

[StatusOptions(Key = "tonnyoverhaul.tonnyStatus", SaveEnabled = true)]
public sealed class ToStatus : BodyStatus {
	public const float MaxFluidVolume = 100f;
	public const float FluidLitersPerUnit = 0.025f;

	public bool IsTonny;
	public float CryoliteVolume = MaxFluidVolume;
	public float PumpHeartRate = 70f;
	public float PumpPressure = 120f;
	public float PumpFibrillationProgress;
	public bool PumpFibrillationForced;
	public float[] TenMin = new float[10];
	public int LastStands;
	public float WakeCooldown;
	public float WakeTimer;
	public float EmpExposure;
	public int LastBreachIndex = -1;
	public float LastBreachMl;

	[JsonIgnore] public float CryoliteVolumePercentage => Mathf.Clamp01(CryoliteVolume / MaxFluidVolume);

	[JsonIgnore] public bool PumpAsystole => PumpHeartRate < 20f;

	[JsonIgnore] public bool CryoliteFibrillationRising =>
		PumpPressure < 88f ||
		PumpHeartRate > 200f ||
		PumpFibrillationForced ||
		EmpExposure > 50f;

	public static float ToLiters(float amount) => amount * FluidLitersPerUnit;

	public static float ToLitersBody(float amount) => Mathf.Max(0f, amount) * FluidLitersPerUnit;

	public void TryStartFibrillation(bool forced = false) {
		if (PumpFibrillationProgress <= 0f) PumpFibrillationProgress = 0.1f;
		if (forced) PumpFibrillationForced = true;
	}

	public void Heal() {
		CryoliteVolume = MaxFluidVolume;
		PumpHeartRate = 70f;
		PumpPressure = 120f;
		PumpFibrillationProgress = 0f;
		PumpFibrillationForced = false;
		WakeCooldown = 0f;
		WakeTimer = 0f;
		EmpExposure = 0f;
		LastBreachIndex = -1;
		LastBreachMl = 0f;
	}
}
