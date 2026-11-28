using CUCoreLib.Helpers;

namespace TonnyOverhaul.Core;

public static class DevHelpers {
	public static void GiveStartingItems(string[] items) {
		CUCoreUtils.CallWhen(CUCoreUtils.IsInWorld, () => {
			foreach (var item in items) {
				CUCoreUtils.GiveItem(item, 1);
			}
		});
	}
}
