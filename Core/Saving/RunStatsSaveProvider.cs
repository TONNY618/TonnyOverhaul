using CUCoreLib.Saving;
using Newtonsoft.Json.Linq;

namespace TonnyOverhaul.Core.Saving;

public sealed class RunStatsSaveProvider : ICustomSaveProvider {
	public int GetVersion() => 1;

	public JToken? Capture() {
		if (RunStats.LampsEaten == 0 && RunStats.MinesTriggered == 0)
			return null;

		return new JObject {
			["lampsEaten"] = RunStats.LampsEaten,
			["minesTriggered"] = RunStats.MinesTriggered,
		};
	}

	public void Restore(JToken payload, int version, SaveRestoreContext context) {
		if (payload is not JObject obj) return;

		RunStats.LampsEaten = obj.Value<int?>("lampsEaten") ?? 0;
		RunStats.MinesTriggered = obj.Value<int?>("minesTriggered") ?? 0;
	}
}
