using CUCoreLib.Helpers;

namespace TonnyOverhaul.Core.Helpers;

public static class DevHelpers {
	public static void GiveStartingItems(string[] items) {
		CUCoreUtils.OnRunStart += () => {
			foreach (var item in items) {
				CUCoreUtils.GiveItem(item, 1);
			}
		};
	}
}
