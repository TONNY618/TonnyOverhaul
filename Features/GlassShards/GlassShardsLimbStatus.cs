using CUCoreLib.Data;

namespace TonnyOverhaul.Features.GlassShards;

[StatusOptions(Key = "tonnyoverhaul.glassShards", SaveEnabled = true)]
public class GlassShardsLimbStatus : LimbStatus {
	public float IrritationTimer;
}
